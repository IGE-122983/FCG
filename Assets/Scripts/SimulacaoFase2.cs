using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SistemaPlanetario.Fase2
{
    [RequireComponent(typeof(InterpretadorFase2))]
    [RequireComponent(typeof(AnimadorOrbitalFase2))]
    public class SimulacaoFase2 : MonoBehaviour
    {
        [Header("Ficheiro e Sementes")]
        [SerializeField] private TextAsset ficheiroConfiguracao;
        [SerializeField] private int sementeDerivacao = 2026;
        [SerializeField] private int sementeOrbita = 12345;
        [SerializeField] private bool faseInicialAleatoria = true;

        [Header("Reprodução e Velocidade (x1 a x10000)")]
        [SerializeField] private float playInterval = 2f;
        [Range(AnimadorOrbitalFase2.VelocidadeMinima, AnimadorOrbitalFase2.VelocidadeMaxima)]
        [SerializeField] private float velocidadeAnimacao = 1f;
        [SerializeField] private Slider velocidadeSlider;

        [Header("Nave Espacial (Opcional)")]
        [SerializeField] private NaveEspacialFase2 naveEspacial;

        [Header("UI")]
        [SerializeField] private TMP_Text stepText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text currentWordText;
        [SerializeField] private TMP_Text velocidadeText;
        [SerializeField] private TMP_Text sementeDerivacaoText;
        [SerializeField] private TMP_Text sementeOrbitaText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button previousButton;

        private readonly LSystemEstocastico motor = new LSystemEstocastico();
        private InterpretadorFase2 interpretador;
        private AnimadorOrbitalFase2 animador;

        private InterpretadorFase2.PassoCena passoAtualCena;
        private bool isPlaying;
        private Coroutine playCoroutine;

        public float VelocidadeAnimacao
        {
            get => velocidadeAnimacao;
            set => AplicarVelocidade(value);
        }

        private void Awake()
        {
            interpretador = GetComponent<InterpretadorFase2>();
            animador = GetComponent<AnimadorOrbitalFase2>();

            if (naveEspacial == null)
                naveEspacial = FindFirstObjectByType<NaveEspacialFase2>();
        }

        private void OnEnable()
        {
            if (velocidadeSlider != null)
            {
                velocidadeSlider.minValue = AnimadorOrbitalFase2.VelocidadeMinima;
                velocidadeSlider.maxValue = AnimadorOrbitalFase2.VelocidadeMaxima;
                velocidadeSlider.value = velocidadeAnimacao;
                velocidadeSlider.onValueChanged.AddListener(AplicarVelocidade);
            }
        }

        private void OnDisable()
        {
            if (velocidadeSlider != null)
                velocidadeSlider.onValueChanged.RemoveListener(AplicarVelocidade);
        }

        private void Start()
        {
            if (!motor.Inicializar(ficheiroConfiguracao, sementeDerivacao, out string erro))
            {
                Debug.LogError($"[Fase 2] {erro}");
                return;
            }

            AplicarVelocidade(velocidadeSlider != null ? velocidadeSlider.value : velocidadeAnimacao);
            ConfigurarNaveEInterprete();
            ReconstruirPassoAtual(null);
            AtualizarUI();
        }

        private void Update()
        {
            AtualizarTextoVelocidade();
        }

        public void AplicarVelocidade(float novaVelocidade)
        {
            velocidadeAnimacao = Mathf.Clamp(
                novaVelocidade,
                AnimadorOrbitalFase2.VelocidadeMinima,
                AnimadorOrbitalFase2.VelocidadeMaxima
            );

            if (animador != null)
                animador.MultiplicadorVelocidade = velocidadeAnimacao;

            if (velocidadeSlider != null && !Mathf.Approximately(velocidadeSlider.value, velocidadeAnimacao))
                velocidadeSlider.SetValueWithoutNotify(velocidadeAnimacao);

            AtualizarTextoVelocidade();
        }

        public void DefinirSementeDerivacao(int novaSemente)
        {
            sementeDerivacao = novaSemente;
            ResetSystem();
        }

        public void DefinirSementeOrbita(int novaSemente)
        {
            sementeOrbita = novaSemente;
            if (interpretador != null)
                interpretador.SementeOrbita = sementeOrbita;

            ReconstruirPassoAtual(passoAtualCena);
            AtualizarUI();
        }

        public void AlternarModoFaseOrbital()
        {
            faseInicialAleatoria = !faseInicialAleatoria;
            if (interpretador != null)
                interpretador.FaseInicialAleatoria = faseInicialAleatoria;

            ReconstruirPassoAtual(passoAtualCena);
            AtualizarUI();
        }

        public void NextStep()
        {
            AvancarInterno();
        }

        private bool AvancarInterno()
        {
            if (!motor.AvancarPasso())
            {
                AtualizarUI();
                return false;
            }

            InterpretadorFase2.PassoCena anterior = passoAtualCena;
            ReconstruirPassoAtual(anterior);
            AtualizarUI();
            return true;
        }

        public void PreviousStep()
        {
            if (!motor.RecuarPasso())
                return;

            InterpretadorFase2.PassoCena anterior = passoAtualCena;
            ReconstruirPassoAtual(anterior);
            AtualizarUI();
        }

        public void PlaySystem()
        {
            if (isPlaying)
            {
                if (playCoroutine != null)
                    StopCoroutine(playCoroutine);

                playCoroutine = null;
                isPlaying = false;
            }
            else
            {
                if (motor.Terminou)
                    return;

                isPlaying = true;
                playCoroutine = StartCoroutine(PlayEvolution());
            }
        }

        private IEnumerator PlayEvolution()
        {
            while (!motor.Terminou)
            {
                if (!AvancarInterno())
                    break;

                yield return new WaitForSeconds(Mathf.Max(0.05f, playInterval));
            }

            isPlaying = false;
            playCoroutine = null;
            AtualizarUI();
        }

        public void ResetSystem()
        {
            if (isPlaying && playCoroutine != null)
            {
                StopCoroutine(playCoroutine);
                playCoroutine = null;
                isPlaying = false;
            }

            if (motor.Config == null)
            {
                if (!motor.Inicializar(ficheiroConfiguracao, sementeDerivacao, out string erro))
                {
                    Debug.LogError($"[Fase 2] {erro}");
                    return;
                }
            }
            else
            {
                motor.ReiniciarComSemente(sementeDerivacao);
            }

            ConfigurarNaveEInterprete();
            interpretador.LimparCena();
            passoAtualCena = null;

            ReconstruirPassoAtual(null);

            if (naveEspacial != null)
                naveEspacial.ReiniciarEstado();

            AtualizarUI();
        }

        private void ConfigurarNaveEInterprete()
        {
            if (interpretador != null)
            {
                interpretador.FaseInicialAleatoria = faseInicialAleatoria;
                interpretador.SementeOrbita = sementeOrbita;
            }

            if (naveEspacial != null && motor.Config != null)
                naveEspacial.Configurar(motor.Config);
        }

        private void ReconstruirPassoAtual(InterpretadorFase2.PassoCena passoAnterior)
        {
            if (interpretador == null || motor.Config == null)
                return;

            InterpretadorFase2.PassoCena novoPasso = interpretador.ConstruirPasso(
                motor.SimbolosAtuais,
                motor.Config,
                motor.PassoAtual
            );

            if (animador != null)
                animador.RegistarPasso(novoPasso, passoAnterior);

            if (naveEspacial != null)
                naveEspacial.DefinirCorposAtratores(novoPasso.corposComMassa);

            if (passoAnterior != null && passoAnterior.raiz != null)
                Destroy(passoAnterior.raiz.gameObject);

            passoAtualCena = novoPasso;
        }

        private void AtualizarUI()
        {
            if (stepText != null)
                stepText.text = $"Passo: {motor.PassoAtual}";

            if (statusText != null)
                statusText.text = motor.Terminou ? "Finished" : "Unfinished";

            if (currentWordText != null)
                currentWordText.text = motor.PalavraAtual;

            if (sementeDerivacaoText != null)
                sementeDerivacaoText.text = $"Seed Derivação: {sementeDerivacao}";

            if (sementeOrbitaText != null)
            {
                string modo = faseInicialAleatoria ? $"PRNG ({sementeOrbita})" : "0 (Fixa)";
                sementeOrbitaText.text = $"Fase Órbita: {modo}";
            }

            if (nextButton != null)
                nextButton.interactable = !motor.Terminou;

            if (previousButton != null)
                previousButton.interactable = motor.PassoAtual > 0;

            AtualizarTextoVelocidade();
        }

        private void AtualizarTextoVelocidade()
        {
            if (velocidadeText != null)
                velocidadeText.text = $"Velocidade: x{velocidadeAnimacao:0.##}";
        }
    }
}