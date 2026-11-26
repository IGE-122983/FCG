using System.Collections;
using System.Globalization;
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
        [Tooltip("Slider em escala logarítmica: 0 = x1, 4 = x10000.")]
        [SerializeField] private Slider velocidadeSlider;
        [SerializeField] private Slider intervaloSlider;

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

        [Header("UI das sementes e da fase (opcional)")]
        [SerializeField] private TMP_InputField sementeDerivacaoInput;
        [SerializeField] private TMP_InputField sementeOrbitaInput;
        [SerializeField] private Toggle faseAleatoriaToggle;
        [Tooltip("Se algum controlo acima não estiver ligado, mostra um painel simples no canto para o substituir.")]
        [SerializeField] private bool painelDeRecurso = true;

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
                velocidadeSlider.minValue = 0f;
                velocidadeSlider.maxValue = 4f;
                velocidadeSlider.wholeNumbers = false;
                velocidadeSlider.SetValueWithoutNotify(Mathf.Log10(Mathf.Max(1f, velocidadeAnimacao)));
                velocidadeSlider.onValueChanged.AddListener(OnSliderVelocidade);
            }

            if (intervaloSlider != null)
            {
                intervaloSlider.SetValueWithoutNotify(playInterval);
                intervaloSlider.onValueChanged.AddListener(DefinirIntervalo);
            }

            if (sementeDerivacaoInput != null) sementeDerivacaoInput.onEndEdit.AddListener(DefinirSementeDerivacaoTexto);
            if (sementeOrbitaInput != null) sementeOrbitaInput.onEndEdit.AddListener(DefinirSementeOrbitaTexto);
            if (faseAleatoriaToggle != null) faseAleatoriaToggle.onValueChanged.AddListener(DefinirFaseAleatoria);
        }

        private void OnDisable()
        {
            if (velocidadeSlider != null) velocidadeSlider.onValueChanged.RemoveListener(OnSliderVelocidade);
            if (intervaloSlider != null) intervaloSlider.onValueChanged.RemoveListener(DefinirIntervalo);
            if (sementeDerivacaoInput != null) sementeDerivacaoInput.onEndEdit.RemoveListener(DefinirSementeDerivacaoTexto);
            if (sementeOrbitaInput != null) sementeOrbitaInput.onEndEdit.RemoveListener(DefinirSementeOrbitaTexto);
            if (faseAleatoriaToggle != null) faseAleatoriaToggle.onValueChanged.RemoveListener(DefinirFaseAleatoria);
        }

        private void Start()
        {
            if (!motor.Inicializar(ficheiroConfiguracao, sementeDerivacao, out string erro))
            {
                Debug.LogError($"[Fase 2] {erro}");
                return;
            }

            if (sementeDerivacaoInput != null) sementeDerivacaoInput.SetTextWithoutNotify(sementeDerivacao.ToString());
            if (sementeOrbitaInput != null) sementeOrbitaInput.SetTextWithoutNotify(sementeOrbita.ToString());
            if (faseAleatoriaToggle != null) faseAleatoriaToggle.SetIsOnWithoutNotify(faseInicialAleatoria);

            AplicarVelocidade(velocidadeAnimacao);
            ConfigurarNaveEAnimador();
            ReconstruirPassoAtual();
            AtualizarUI();
        }

        // ---------------------------------------------------------------
        //  Velocidade da animação (x1 a x10^4)
        // ---------------------------------------------------------------
        private void OnSliderVelocidade(float valorLog)
        {
            AplicarVelocidade(Mathf.Pow(10f, valorLog));
        }

        public void AplicarVelocidade(float novaVelocidade)
        {
            velocidadeAnimacao = Mathf.Clamp(novaVelocidade, AnimadorOrbitalFase2.VelocidadeMinima, AnimadorOrbitalFase2.VelocidadeMaxima);

            if (animador != null)
                animador.MultiplicadorVelocidade = velocidadeAnimacao;

            if (velocidadeSlider != null)
                velocidadeSlider.SetValueWithoutNotify(Mathf.Log10(velocidadeAnimacao));

            AtualizarTextoVelocidade();
        }

        public void DefinirIntervalo(float segundos)
        {
            playInterval = Mathf.Max(0.05f, segundos);
        }

        // ---------------------------------------------------------------
        //  Sementes e fase inicial
        // ---------------------------------------------------------------
        public void DefinirSementeDerivacao(int novaSemente)
        {
            sementeDerivacao = novaSemente;
            ResetSystem();
        }

        public void DefinirSementeDerivacaoTexto(string texto)
        {
            if (int.TryParse(texto, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
                DefinirSementeDerivacao(v);
        }

        public void DefinirSementeOrbita(int novaSemente)
        {
            sementeOrbita = novaSemente;
            ReiniciarFases();
        }

        public void DefinirSementeOrbitaTexto(string texto)
        {
            if (int.TryParse(texto, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
                DefinirSementeOrbita(v);
        }

        public void DefinirFaseAleatoria(bool aleatoria)
        {
            faseInicialAleatoria = aleatoria;
            ReiniciarFases();
        }

        public void AlternarModoFaseOrbital()
        {
            DefinirFaseAleatoria(!faseInicialAleatoria);
            if (faseAleatoriaToggle != null) faseAleatoriaToggle.SetIsOnWithoutNotify(faseInicialAleatoria);
        }

        private void ReiniciarFases()
        {
            ConfigurarNaveEAnimador();
            animador.Esquecer();
            ReconstruirPassoAtual();
            AtualizarUI();
        }

        // ---------------------------------------------------------------
        //  Passos
        // ---------------------------------------------------------------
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

            ReconstruirPassoAtual();
            AtualizarUI();
            return true;
        }

        public void PreviousStep()
        {
            if (!motor.RecuarPasso())
                return;

            ReconstruirPassoAtual();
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

            ConfigurarNaveEAnimador();
            animador.Esquecer();
            interpretador.LimparCena();
            passoAtualCena = null;
            ReconstruirPassoAtual();

            if (naveEspacial != null)
                naveEspacial.ReiniciarEstado();

            AtualizarUI();
        }

        private void ConfigurarNaveEAnimador()
        {
            if (animador != null)
            {
                animador.FaseInicialAleatoria = faseInicialAleatoria;
                animador.SementeOrbita = sementeOrbita;
            }

            if (naveEspacial != null && motor.Config != null)
                naveEspacial.Configurar(motor.Config);
        }

        private void ReconstruirPassoAtual()
        {
            if (interpretador == null || motor.Config == null)
                return;

            InterpretadorFase2.PassoCena novo = interpretador.ConstruirPasso(motor.SimbolosAtuais, motor.Config, motor.PassoAtual);

            if (animador != null)
                animador.RegistarPasso(novo);

            if (naveEspacial != null)
                naveEspacial.DefinirCorposAtratores(novo.corposComMassa);

            if (passoAtualCena != null && passoAtualCena.raiz != null)
                Destroy(passoAtualCena.raiz.gameObject);

            passoAtualCena = novo;
        }

        // ---------------------------------------------------------------
        //  UI
        // ---------------------------------------------------------------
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
                sementeOrbitaText.text = faseInicialAleatoria ? $"Fase Órbita: aleatória ({sementeOrbita})" : "Fase Órbita: 0";

            if (nextButton != null)
                nextButton.interactable = !motor.Terminou;

            if (previousButton != null)
                previousButton.interactable = motor.PassoAtual > 0;

            AtualizarTextoVelocidade();
        }

        private string TextoVelocidade()
        {
            var nf = new NumberFormatInfo { NumberGroupSeparator = " " };
            return "x" + Mathf.RoundToInt(velocidadeAnimacao).ToString("N0", nf);
        }

        private void AtualizarTextoVelocidade()
        {
            if (velocidadeText != null)
                velocidadeText.text = $"Velocidade: {TextoVelocidade()}";
        }

        // ---------------------------------------------------------------
        //  Painel de recurso (só aparece para os controlos que não estão ligados na cena)
        // ---------------------------------------------------------------
        private string textoSemD, textoSemO;
        private GUIStyle estiloCaixa, estiloTexto;

        private void OnGUI()
        {
            if (!painelDeRecurso) return;

            bool faltaSementes = sementeDerivacaoInput == null || sementeOrbitaInput == null;
            bool faltaFase = faseAleatoriaToggle == null;
            bool faltaVelocidade = velocidadeSlider == null;
            if (!faltaSementes && !faltaFase && !faltaVelocidade) return;

            if (estiloCaixa == null)
            {
                estiloCaixa = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
                estiloTexto = new GUIStyle(GUI.skin.label) { fontSize = 12 };
                textoSemD = sementeDerivacao.ToString();
                textoSemO = sementeOrbita.ToString();
            }

            float w = 240f, x = Screen.width - w - 16f, y = 16f;
            GUILayout.BeginArea(new Rect(x, y, w, 230f), estiloCaixa);

            if (faltaSementes)
            {
                GUILayout.Label("Semente da derivação", estiloTexto);
                GUILayout.BeginHorizontal();
                textoSemD = GUILayout.TextField(textoSemD);
                if (GUILayout.Button("OK", GUILayout.Width(40))) DefinirSementeDerivacaoTexto(textoSemD);
                GUILayout.EndHorizontal();

                GUILayout.Label("Semente da órbita", estiloTexto);
                GUILayout.BeginHorizontal();
                textoSemO = GUILayout.TextField(textoSemO);
                if (GUILayout.Button("OK", GUILayout.Width(40))) DefinirSementeOrbitaTexto(textoSemO);
                GUILayout.EndHorizontal();
            }

            if (faltaFase)
            {
                bool novo = GUILayout.Toggle(faseInicialAleatoria, faseInicialAleatoria ? " Fase inicial: aleatória" : " Fase inicial: zero");
                if (novo != faseInicialAleatoria) DefinirFaseAleatoria(novo);
            }

            if (faltaVelocidade)
            {
                GUILayout.Label($"Velocidade: {TextoVelocidade()}", estiloTexto);
                float v = GUILayout.HorizontalSlider(Mathf.Log10(velocidadeAnimacao), 0f, 4f);
                if (!Mathf.Approximately(v, Mathf.Log10(velocidadeAnimacao))) AplicarVelocidade(Mathf.Pow(10f, v));
            }

            GUILayout.EndArea();
        }
    }
}
