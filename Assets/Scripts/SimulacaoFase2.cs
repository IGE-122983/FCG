using System.Collections;
using System.Collections.Generic;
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

        [Header("Nave Espacial")]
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
        [SerializeField] private Button playButton;
        [SerializeField] private Button resetButton;    

        [Header("UI das sementes e da fase")]
        [SerializeField] private TMP_InputField sementeDerivacaoInput;
        [SerializeField] private TMP_InputField sementeOrbitaInput;
        [SerializeField] private Toggle faseAleatoriaToggle;

        [Header("Seleção de Ficheiro de Configuração")]
        [SerializeField] private List<TextAsset> ficheirosDisponiveis = new List<TextAsset>();
        [SerializeField] private TMP_Dropdown configDropdown;
        [SerializeField] private Button carregarFicheiroExternoButton; // Opcional (só funciona no Editor Windows/Mac)

        [Header("Feedback na Tela")]
        [SerializeField] private TMP_Text mensagemFeedbackText;
        [SerializeField] private float duracaoMensagem = 4f;
        private Coroutine mensagemCoroutine;

        private void MostrarMensagem(string texto, bool sucesso)
        {
            if (mensagemFeedbackText == null) return;

            mensagemFeedbackText.text = texto;
            // Verde/dourado claro para sucesso, vermelho suave para erro
            mensagemFeedbackText.color = sucesso
                ? new Color(0.45f, 0.90f, 0.55f, 1f)
                : new Color(0.95f, 0.35f, 0.35f, 1f);

            if (mensagemCoroutine != null)
                StopCoroutine(mensagemCoroutine);

            mensagemCoroutine = StartCoroutine(LimparMensagemDepois(sucesso ? duracaoMensagem : duracaoMensagem + 2f));
        }

        private IEnumerator LimparMensagemDepois(float segundos)
        {
            yield return new WaitForSeconds(segundos);
            if (mensagemFeedbackText != null)
                mensagemFeedbackText.text = string.Empty;
            mensagemCoroutine = null;
        }
        private readonly LSystemEstocastico motor = new LSystemEstocastico();
        private InterpretadorFase2 interpretador;
        private AnimadorOrbitalFase2 animador;
        private IluminacaoSistemaFase2 iluminacao;   // luz da estrela: lado de dia / lado de noite
        private LinhasOrbitaFase2 linhasOrbita;      // linha da órbita de cada planeta e lua (tecla O)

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

            // A iluminação é criada aqui para não ser preciso mexer na cena
            iluminacao = GetComponent<IluminacaoSistemaFase2>();
            if (iluminacao == null) iluminacao = gameObject.AddComponent<IluminacaoSistemaFase2>();

            linhasOrbita = GetComponent<LinhasOrbitaFase2>();
            if (linhasOrbita == null) linhasOrbita = gameObject.AddComponent<LinhasOrbitaFase2>();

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

            if (sementeDerivacaoInput != null) sementeDerivacaoInput.onEndEdit.AddListener(DefinirSementeDerivacaoTexto);
            if (sementeOrbitaInput != null) sementeOrbitaInput.onEndEdit.AddListener(DefinirSementeOrbitaTexto);
            if (faseAleatoriaToggle != null) faseAleatoriaToggle.onValueChanged.AddListener(DefinirFaseAleatoria);

            if (configDropdown != null)
                configDropdown.onValueChanged.AddListener(SelecionarConfigPorIndice);

            if (carregarFicheiroExternoButton != null)
                carregarFicheiroExternoButton.onClick.AddListener(AbrirExploradorFicheiros);
        }

        private void OnDisable()
        {
            if (velocidadeSlider != null) velocidadeSlider.onValueChanged.RemoveListener(OnSliderVelocidade);
            if (sementeDerivacaoInput != null) sementeDerivacaoInput.onEndEdit.RemoveListener(DefinirSementeDerivacaoTexto);
            if (sementeOrbitaInput != null) sementeOrbitaInput.onEndEdit.RemoveListener(DefinirSementeOrbitaTexto);
            if (faseAleatoriaToggle != null) faseAleatoriaToggle.onValueChanged.RemoveListener(DefinirFaseAleatoria);

            if (configDropdown != null)
                configDropdown.onValueChanged.RemoveListener(SelecionarConfigPorIndice);

            if (carregarFicheiroExternoButton != null)
                carregarFicheiroExternoButton.onClick.RemoveListener(AbrirExploradorFicheiros);
        }

        private void Start()
        {
            ConfigurarDropdownFicheiros();

            if (!motor.Inicializar(ficheiroConfiguracao, sementeDerivacao, out string erro))
            {
                Debug.LogError($"[Fase 2] {erro}");
                MostrarMensagem($"Erro: {erro}", false);
                return;
            }

            if (sementeDerivacaoInput != null) sementeDerivacaoInput.SetTextWithoutNotify(sementeDerivacao.ToString());
            if (sementeOrbitaInput != null) sementeOrbitaInput.SetTextWithoutNotify(sementeOrbita.ToString());
            if (faseAleatoriaToggle != null) faseAleatoriaToggle.SetIsOnWithoutNotify(faseInicialAleatoria);

            AplicarVelocidade(velocidadeAnimacao);
            ConfigurarNaveEAnimador();
            ReconstruirPassoAtual();
            AtualizarUI();

            if (ficheiroConfiguracao != null)
                MostrarMensagem($"Carregado: {ficheiroConfiguracao.name}", true);
        }

        // ---------------------------------------------------------------
        //  Seleção de Ficheiro de Configuração
        // ---------------------------------------------------------------
        private void ConfigurarDropdownFicheiros()
        {
            if (ficheiroConfiguracao != null && !ficheirosDisponiveis.Contains(ficheiroConfiguracao))
                ficheirosDisponiveis.Insert(0, ficheiroConfiguracao);

            if (configDropdown == null) return;

            configDropdown.ClearOptions();
            var opcoes = new List<string>();
            foreach (var f in ficheirosDisponiveis)
                opcoes.Add(f != null ? f.name : "Sem nome");

            configDropdown.AddOptions(opcoes);

            int idxAtual = ficheirosDisponiveis.IndexOf(ficheiroConfiguracao);
            if (idxAtual >= 0)
                configDropdown.SetValueWithoutNotify(idxAtual);
        }

        public void SelecionarConfigPorIndice(int indice)
        {
            if (indice < 0 || indice >= ficheirosDisponiveis.Count) return;

            TextAsset escolhido = ficheirosDisponiveis[indice];
            if (escolhido == null) return;

            ficheiroConfiguracao = escolhido;

            if (!motor.Inicializar(ficheiroConfiguracao, sementeDerivacao, out string erro))
            {
                Debug.LogError($"[Fase 2] Erro ao carregar '{escolhido.name}': {erro}");
                MostrarMensagem($"Erro em '{escolhido.name}': {erro}", false);
                return;
            }

            ResetSystem();
            MostrarMensagem($"Configuração '{escolhido.name}' carregada!", true);
        }

        public void AbrirExploradorFicheiros()
        {
#if UNITY_EDITOR
            string caminho = UnityEditor.EditorUtility.OpenFilePanel("Escolher Ficheiro de Configuração", "", "txt");
            if (string.IsNullOrEmpty(caminho)) return;

            string nomeFicheiro = System.IO.Path.GetFileName(caminho);
            string conteudo = System.IO.File.ReadAllText(caminho);

            if (!motor.InicializarComTexto(conteudo, sementeDerivacao, out string erro))
            {
                Debug.LogError($"[Fase 2] Ficheiro inválido: {erro}");
                MostrarMensagem($"Ficheiro inválido ({nomeFicheiro}): {erro}", false);
                return;
            }

            ficheiroConfiguracao = new TextAsset(conteudo) { name = System.IO.Path.GetFileNameWithoutExtension(caminho) };
            ResetSystem();
            MostrarMensagem($"Ficheiro '{nomeFicheiro}' carregado!", true);
#else
            MostrarMensagem("Explorador disponível apenas no Unity Editor.", false);
#endif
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

            if (iluminacao != null)
                iluminacao.AjustarParaPasso(novo);

            if (linhasOrbita != null)
                linhasOrbita.CriarParaPasso(novo);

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

            // Atualiza estado e aparência visual dos botões
            AtualizarEstadoBotao(nextButton, !motor.Terminou);
            AtualizarEstadoBotao(previousButton, motor.PassoAtual > 0);
            AtualizarEstadoBotao(playButton,!motor.Terminou);
            AtualizarEstadoBotao(resetButton, motor.PassoAtual > 0);

            AtualizarTextoVelocidade();
        }

        private static void AtualizarEstadoBotao(Button botao, bool ativo)
        {
            if (botao == null) return;

            botao.interactable = ativo;

            // Garante que existe um CanvasGroup para baixar a opacidade do botão E do ícone/texto
            CanvasGroup cg = botao.GetComponent<CanvasGroup>();
            if (cg == null)
                cg = botao.gameObject.AddComponent<CanvasGroup>();

            cg.alpha = ativo ? 1f : 0.25f; // 100% visível quando ativo, 25% opaco (apagado) quando desativado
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
    }
}