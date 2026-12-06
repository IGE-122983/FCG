using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Controla a interface e a execução passo a passo do L-System na Fase 1.
[RequireComponent(typeof(Interpretador))]
[RequireComponent(typeof(Transicoes))]
public class SimulacaoUI : MonoBehaviour
{
    [Header("L-System")]
    [SerializeField] private TextAsset systemFile;

    [Header("Planet Settings")]
    [SerializeField] private Slider radiusSlider;
    [SerializeField] private float playInterval = 2f;

    [Header("Transições")]
    [Tooltip("Anima a passagem entre passos em vez de apagar e desenhar tudo de novo.")]
    [SerializeField] private bool animarTransicoes = true;
    [Tooltip("Duração de cada transição, em segundos.")]
    [SerializeField] private float duracaoTransicao = 2f;

    [Header("UI")]
    [SerializeField] private TMPro.TMP_Text stepText;
    [SerializeField] private TMPro.TMP_Text statusText;
    [SerializeField] private TMPro.TMP_Text currentWordText;
    [SerializeField] private Button nextButton;

    private float radius = 3f;
    private LSystem motor = new LSystem();
    private Interpretador interpretador;
    private Transicoes transicoes;
    private Interpretador.Passo passoVisivel;
    private bool isPlaying = false;
    private Coroutine playCoroutine;

    void Awake()
    {
        interpretador = GetComponent<Interpretador>();
        transicoes = GetComponent<Transicoes>();
    }

    private void OnEnable()
    {
        if (radiusSlider != null)
            radiusSlider.onValueChanged.AddListener(OnRadiusChanged);
    }

    void Start()
    {
        motor.CarregarFicheiro(systemFile);

        if (string.IsNullOrEmpty(motor.Axiom))
        {
            Debug.LogError("Não foi possível carregar o axioma!");
            return;
        }

        if (radiusSlider != null)
            radius = radiusSlider.value;

        UpdateEvolutionInfo();
        DrawCurrentStep();
    }

    private void OnDisable()
    {
        if (radiusSlider != null)
            radiusSlider.onValueChanged.RemoveListener(OnRadiusChanged);
    }

    public void PlaySystem()
    {
        if (isPlaying)
        {
            StopCoroutine(playCoroutine);
            isPlaying = false;
            playCoroutine = null;
        }
        else
        {
            if (motor.Terminou)
                return;

            isPlaying = true;
            playCoroutine = StartCoroutine(PlayEvolution());
        }
    }

    public void PreviousStep()
    {
        if (!motor.RecuarPasso())
            return;

        UpdateEvolutionInfo();
        MudarDePasso(false);
    }

    public void NextStep()
    {
        AvancarInterno();
    }

    public void ResetSystem()
    {
        if (isPlaying)
        {
            StopCoroutine(playCoroutine);
            isPlaying = false;
            playCoroutine = null;
        }

        motor.Reiniciar();
        DrawCurrentStep();
        UpdateEvolutionInfo();
    }

    private void UpdateEvolutionInfo()
    {
        if (stepText != null)
            stepText.text = $"{motor.CurrentStep}";

        if (statusText != null)
            statusText.text = motor.Terminou ? "Finished" : "Unfinished";

        if (currentWordText != null && motor.History.Count > 0)
            currentWordText.text = motor.PalavraAtual;

        if (nextButton != null)
            nextButton.interactable = !motor.Terminou;
    }

    private void OnRadiusChanged(float value)
    {
        radius = value;
        ResetSystem();
    }

    private IEnumerator PlayEvolution()
    {
        while (!motor.Terminou)
        {
            if (!AvancarInterno())
                break;

            float espera = animarTransicoes ? Mathf.Max(playInterval, duracaoTransicao) : playInterval;
            yield return new WaitForSeconds(espera);
        }

        isPlaying = false;
        playCoroutine = null;
        UpdateEvolutionInfo();
    }

    private bool AvancarInterno()
    {
        if (!motor.AvancarPasso())
        {
            UpdateEvolutionInfo();
            return false;
        }

        UpdateEvolutionInfo();
        MudarDePasso(true);
        return true;
    }

    // Desenha a etapa atual de uma vez, sem animação (início, Reset, slider do raio)
    private void DrawCurrentStep()
    {
        transicoes.TerminarTransicao();
        interpretador.LimparPassos();
        passoVisivel = interpretador.ConstruirPasso(motor.PalavraAtual, motor.CurrentStep, radius);
    }

    private void MudarDePasso(bool paraAFrente)
    {
        if (!animarTransicoes || passoVisivel == null || duracaoTransicao <= 0f)
        {
            DrawCurrentStep();
            return;
        }

        Interpretador.Passo novo = interpretador.ConstruirPasso(motor.PalavraAtual, motor.CurrentStep, radius);
        transicoes.IniciarTransicaoComMapa(passoVisivel, novo, paraAFrente, duracaoTransicao, null);
        passoVisivel = novo;
    }
}
