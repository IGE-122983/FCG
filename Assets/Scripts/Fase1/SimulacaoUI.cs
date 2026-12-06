using System.Collections;
using UnityEngine;
using UnityEngine.UI;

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
    [SerializeField] private Button previousButton;
    [SerializeField] private Button playButton;
    [SerializeField] private Button resetButton;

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

        // Atualiza a UI caso o objeto seja reativado pelo GestorFases
        if (!string.IsNullOrEmpty(motor.Axiom))
        {
            UpdateEvolutionInfo();
            DrawCurrentStep();
        }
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

        if (isPlaying && playCoroutine != null)
        {
            StopCoroutine(playCoroutine);
            isPlaying = false;
            playCoroutine = null;
        }

        if (transicoes != null)
            transicoes.TerminarTransicao();

        if (interpretador != null)
            interpretador.LimparPassos();
    }

    public void PlaySystem()
    {
        if (!gameObject.activeInHierarchy)
            return;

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
        if (isPlaying && playCoroutine != null)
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

        // Desativa Next e Play no fim da evolução
        AtualizarEstadoBotao(nextButton, !motor.Terminou);
        AtualizarEstadoBotao(playButton, !motor.Terminou);

        // Desativa Previous e Reset no início (Passo 0)
        AtualizarEstadoBotao(previousButton, motor.CurrentStep > 0);
        AtualizarEstadoBotao(resetButton, motor.CurrentStep > 0);
    }

    private static void AtualizarEstadoBotao(Button botao, bool ativo)
    {
        if (botao == null) return;

        botao.interactable = ativo;

        // Garante que não fica nenhum CanvasGroup a tornar o botão transparente
        CanvasGroup cg = botao.GetComponent<CanvasGroup>();
        if (cg != null)
            Destroy(cg);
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