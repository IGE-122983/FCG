using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using SistemaPlanetario.Visuais;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SistemaPlanetario.Fase2
{
    // Nave espacial sujeita à lei da atração universal de Newton:
    //   F = G · m_nave · m_corpo / r²   (somada para a estrela, planetas e luas)
    // Visual "Interceptor", feito só com primitivas do Unity.
    public class NaveEspacialFase2 : MonoBehaviour
    {
        [Header("Parâmetros Físicos (lidos da configuração)")]
        [SerializeField] private float massaNave = 1f;
        [SerializeField] private float constanteG = 0.01f;
        [Tooltip("Evita forças infinitas quando a nave fica muito próxima do centro de um corpo.")]
        [SerializeField] private float distanciaMinima = 0.25f;

        [Header("Controlo de Propulsão e Rotação")]
        [Tooltip("Força dos motores principais (N).")]
        [SerializeField] private float forcaPropulsao = 1.5f;
        [Tooltip("Força dos propulsores de subir/descer (N).")]
        [SerializeField] private float forcaLateralVertical = 1.2f;
        [SerializeField] private float velocidadeRotacaoDeg = 90f;
        [Tooltip("Velocidade máxima permitida (0 = sem limite).")]
        [SerializeField] private float velocidadeMaxima = 12f;

        [Header("Estado Inicial")]
        [SerializeField] private Vector3 posicaoInicial = new Vector3(0f, 3f, -12f);
        [SerializeField] private Vector3 rotacaoInicialEuler = Vector3.zero;

        [Header("Aparência")]
        [SerializeField] private float escalaVisual = 0.3f;
        [Tooltip("Comprimento da seta da gravidade por cada m/s² de aceleração.")]
        [SerializeField] private float escalaSetaGravidade = 15f;
        [SerializeField] private float duracaoRasto = 8f;

        public enum ModoColisao
        {
            Nenhum,
            BloquearEDeslizar,
            Ressaltar
        }

        [Header("Colisão com Corpos Celestes")]
        [SerializeField] private ModoColisao modoColisao = ModoColisao.BloquearEDeslizar;
        [SerializeField] private float margemRaio = 0.05f;
        [Range(0f, 1f)]
        [SerializeField] private float restituicaoRessalto = 0.35f;
        [SerializeField] private float impulsoContornoOutrosCorpos = 0.8f;
        [SerializeField] private float duracaoAvisoMorte = 2.5f;

        [Header("Explosão")]
        [Tooltip("Se ativo, a nave explode ao bater em QUALQUER corpo (estrela, planetas e luas). Se não, só na estrela; nos outros aplica o modo de colisão.")]
        [SerializeField] private bool explodirEmPlanetasELuas = true;
        [Tooltip("Tempo entre a explosão e a nave voltar à posição inicial (s).")]
        [SerializeField] private float tempoAteReiniciar = 1.8f;
        [Tooltip("Depois de reiniciar, a nave não colide durante este tempo (s).")]
        [SerializeField] private float tempoInvulneravel = 1f;
        [Tooltip("Tamanho da explosão (1 = do tamanho da nave, mais ou menos).")]
        [SerializeField] private float escalaExplosao = 1f;

        [Header("Câmara de perseguição (tecla V)")]
        [SerializeField] private float distanciaCamara = 2.2f;
        [SerializeField] private float alturaCamara = 0.8f;

        [Header("HUD (opcional; se vazio aparece um painel simples)")]
        [SerializeField] private TMP_Text hudText;

        private Vector3 velocidade;
        private Vector3 aceleracaoGravidadeAtual;
        private InterpretadorFase2.CorpoEstelarInfo corpoMaisForte;
        private readonly List<InterpretadorFase2.CorpoEstelarInfo> corposAtratores = new List<InterpretadorFase2.CorpoEstelarInfo>();

        private string mensagemEventoHud;
        private float temporizadorAvisoHud;

        // Explosão
        private bool destruida;
        private float invulneravelAte;
        private Coroutine rotinaExplosao;

        // Visual
        private Transform visual;
        private readonly List<ParticleSystem> motores = new List<ParticleSystem>();
        private Renderer luzBombordo, luzEstibordo;
        private TrailRenderer rasto;
        private LineRenderer setaGravidade;
        private bool propulsorLigado;

        // Câmara
        private bool perseguir;
        private Camera camara;
        private Behaviour controladorCamara;

        public Vector3 Velocidade => velocidade;
        public Vector3 AceleracaoGravidade => aceleracaoGravidadeAtual;
        public float MassaNave => massaNave;

        public void Configurar(ConfiguracaoFase2 config)
        {
            if (config == null) return;
            massaNave = Mathf.Max(0.0001f, config.massaNave);
            constanteG = config.constanteGravitacionalG;
        }

        public void DefinirCorposAtratores(IEnumerable<InterpretadorFase2.CorpoEstelarInfo> corpos)
        {
            corposAtratores.Clear();
            if (corpos == null) return;

            foreach (var c in corpos)
                if (c != null && c.massa > 0f)
                    corposAtratores.Add(c);
        }

        public bool Destruida => destruida;

        public void ReiniciarEstado()
        {
            // Se estava a meio de uma explosão, cancela a espera
            if (rotinaExplosao != null)
            {
                StopCoroutine(rotinaExplosao);
                rotinaExplosao = null;
            }

            transform.position = posicaoInicial;
            transform.rotation = Quaternion.Euler(rotacaoInicialEuler);
            velocidade = Vector3.zero;
            aceleracaoGravidadeAtual = Vector3.zero;

            // Volta a mostrar a nave (escondida durante a explosão)
            destruida = false;
            invulneravelAte = Time.time + tempoInvulneravel;
            if (visual != null) visual.gameObject.SetActive(true);
            if (setaGravidade != null) setaGravidade.enabled = true;
            if (rasto != null)
            {
                rasto.Clear();
                rasto.emitting = true;
            }
        }

        public void TravarMovimento()
        {
            velocidade = Vector3.zero;
            aceleracaoGravidadeAtual = Vector3.zero;
        }

        private void Start()
        {
            // Esconde visuais antigos (a cápsula provisória) e constrói o Interceptor
            foreach (string antigo in new[] { "CascoNave", "CabineNave" })
            {
                Transform t = transform.Find(antigo);
                if (t != null) Destroy(t.gameObject);
            }
            foreach (var r in GetComponents<Renderer>()) r.enabled = false;

            ConstruirVisual();
            ReiniciarEstado();

            camara = Camera.main;
            if (camara != null) controladorCamara = camara.GetComponent<CameraController>();
        }

        // ===================================================================
        //  Física
        // ===================================================================
        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            // Destruída: fica parada no sítio da explosão até reiniciar
            if (destruida) return;

            Vector3 forcaGravitica = CalcularForcaGravitacionalTotal();
            Vector3 forcaMotores = LerForcaPropulsao();

            aceleracaoGravidadeAtual = forcaGravitica / massaNave;
            Vector3 aceleracao = (forcaGravitica + forcaMotores) / massaNave;

            // Euler semi-implícito; sem atrito (no espaço não há)
            velocidade += aceleracao * dt;
            if (velocidadeMaxima > 0f && velocidade.magnitude > velocidadeMaxima)
                velocidade = velocidade.normalized * velocidadeMaxima;

            transform.position += velocidade * dt;

            if (modoColisao != ModoColisao.Nenhum)
                ResolverColisoes();
        }

        private static bool EhEstrela(InterpretadorFase2.CorpoEstelarInfo corpo)
        {
            if (corpo == null || string.IsNullOrEmpty(corpo.simbolo)) return false;
            return corpo.simbolo == "Ea" || corpo.simbolo == "Eb";
        }

        private void ResolverColisoes()
        {
            // Acabou de reiniciar: dá um instante para sair de perto dos corpos
            if (Time.time < invulneravelAte) return;

            foreach (var corpo in corposAtratores)
            {
                if (corpo == null || corpo.massa <= 0f) continue;

                Vector3 centro = corpo.transform.position;
                float raioLimite = Mathf.Max(0.01f, corpo.raio) + Mathf.Max(0f, margemRaio);

                Vector3 delta = transform.position - centro;
                float dist = delta.magnitude;

                if (dist < raioLimite)
                {
                    // Estrela: explode sempre. Planetas e luas: explode se a opção estiver ativa.
                    if (EhEstrela(corpo) || explodirEmPlanetasELuas)
                    {
                        Explodir(corpo);
                        return;
                    }

                    Vector3 normal = dist > 0.0001f ? (delta / dist) : Vector3.up;

                    // Mantém a nave fora da superfície do corpo
                    transform.position = centro + normal * raioLimite;

                    float velParaDentro = Vector3.Dot(velocidade, normal);
                    if (velParaDentro < 0f)
                    {
                        if (modoColisao == ModoColisao.Ressaltar)
                        {
                            velocidade -= normal * ((1f + restituicaoRessalto) * velParaDentro);
                        }
                        else
                        {
                            // Remove a velocidade que entra e mantém/ajuda o deslize tangencial à volta do corpo
                            velocidade -= normal * velParaDentro;

                            Vector3 tangente = velocidade - normal * Vector3.Dot(velocidade, normal);
                            if (tangente.sqrMagnitude < 0.04f)
                            {
                                Vector3 dirTangente = Vector3.Cross(normal, Vector3.up);
                                if (dirTangente.sqrMagnitude < 0.001f)
                                    dirTangente = Vector3.Cross(normal, Vector3.right);
                                dirTangente.Normalize();

                                velocidade += dirTangente * impulsoContornoOutrosCorpos;
                            }
                        }
                    }
                }
            }
        }

        private Vector3 CalcularForcaGravitacionalTotal()
        {
            Vector3 total = Vector3.zero;
            Vector3 posNave = transform.position;
            float maisForte = 0f;
            corpoMaisForte = null;

            foreach (var corpo in corposAtratores)
            {
                if (corpo == null || corpo.massa <= 0f) continue;

                Vector3 direcao = corpo.transform.position - posNave;
                float raioSeguranca = Mathf.Max(0.01f, corpo.raio) + Mathf.Max(0f, margemRaio);
                float minDist = Mathf.Max(distanciaMinima, raioSeguranca);
                float distSqr = Mathf.Max(direcao.sqrMagnitude, minDist * minDist);

                // F = G * (m_nave * m_corpo) / r^2
                float intensidade = constanteG * massaNave * corpo.massa / distSqr;
                total += direcao.normalized * intensidade;

                if (intensidade > maisForte)
                {
                    maisForte = intensidade;
                    corpoMaisForte = corpo;
                }
            }

            return total;
        }

        private Vector3 LerForcaPropulsao()
        {
            float frente = 0f;
            if (Tecla("w") || Tecla("up")) frente += 1f;
            if (Tecla("s") || Tecla("down")) frente -= 1f;

            float vertical = 0f;
            if (Tecla("space")) vertical += 1f;
            if (Tecla("c")) vertical -= 1f;

            propulsorLigado = frente > 0f;

            return transform.forward * (frente * forcaPropulsao) +
                   transform.up * (vertical * forcaLateralVertical);
        }

        // ===================================================================
        //  Controlo, efeitos e câmara
        // ===================================================================
        private void Update()
        {
            float dt = Time.deltaTime;

            if (destruida)
            {
                // Sem controlo enquanto explode; N reinicia já
                if (TeclaCarregada("v")) AlternarCamara();
                if (TeclaCarregada("n")) ReiniciarEstado();
                AtualizarEfeitos();
                return;
            }

            float yaw = 0f;   // A / D
            if (Tecla("d") || Tecla("right")) yaw += 1f;
            if (Tecla("a") || Tecla("left")) yaw -= 1f;

            float pitch = 0f; // R / F
            if (Tecla("f")) pitch += 1f;
            if (Tecla("r")) pitch -= 1f;

            float roll = 0f;  // Q / E
            if (Tecla("q")) roll += 1f;
            if (Tecla("e")) roll -= 1f;

            transform.Rotate(new Vector3(pitch, yaw, roll) * (velocidadeRotacaoDeg * dt), Space.Self);

            if (TeclaCarregada("v")) AlternarCamara();
            if (TeclaCarregada("n")) ReiniciarEstado();
            if (TeclaCarregada("x")) TravarMovimento();

            AtualizarEfeitos();
        }

        private void LateUpdate()
        {
            if (!perseguir || camara == null) return;

            Vector3 alvo = transform.position - transform.forward * distanciaCamara + transform.up * alturaCamara;
            camara.transform.position = Vector3.Lerp(camara.transform.position, alvo, 1f - Mathf.Exp(-8f * Time.deltaTime));
            Vector3 olhar = transform.position + transform.forward * 1.5f - camara.transform.position;
            camara.transform.rotation = Quaternion.Slerp(camara.transform.rotation, Quaternion.LookRotation(olhar, transform.up), 1f - Mathf.Exp(-8f * Time.deltaTime));
        }

        private void AlternarCamara()
        {
            perseguir = !perseguir;
            if (controladorCamara != null) controladorCamara.enabled = !perseguir;
        }

        private void AtualizarEfeitos()
        {
            if (temporizadorAvisoHud > 0f)
            {
                temporizadorAvisoHud -= Time.deltaTime;
                if (temporizadorAvisoHud <= 0f)
                {
                    temporizadorAvisoHud = 0f;
                    mensagemEventoHud = null;
                }
            }

            // Chama dos motores: pequena em repouso, grande com W
            foreach (var ps in motores)
            {
                var emissao = ps.emission;
                emissao.rateOverTime = propulsorLigado ? 140f : 25f;
                var main = ps.main;
                main.startSpeed = propulsorLigado ? 9f : 2.5f;
            }

            // Luzes de navegação a piscar
            bool acesa = Mathf.Repeat(Time.time, 1f) < 0.5f;
            if (luzBombordo != null) luzBombordo.enabled = acesa;
            if (luzEstibordo != null) luzEstibordo.enabled = acesa;

            // Seta da gravidade total
            if (setaGravidade != null)
            {
                float comprimento = Mathf.Min(4f, aceleracaoGravidadeAtual.magnitude * escalaSetaGravidade);
                Vector3 inicio = transform.position;
                setaGravidade.SetPosition(0, inicio);
                setaGravidade.SetPosition(1, inicio + aceleracaoGravidadeAtual.normalized * comprimento);
            }

            if (hudText != null) hudText.text = TextoHud();
        }

        private string TextoHud()
        {
            string corpo = corpoMaisForte == null ? "—" : NomeCorpo(corpoMaisForte.simbolo);
            string baseTexto = $"Velocidade  {velocidade.magnitude:0.00} m/s\n|g|  {aceleracaoGravidadeAtual.magnitude:0.000} m/s²\nAtração maior  {corpo}\nMassa  {massaNave:0.##} kg";
            if (!string.IsNullOrEmpty(mensagemEventoHud))
                baseTexto += $"\n{mensagemEventoHud}";
            return baseTexto;
        }

        private static string NomeCorpo(string s)
        {
            switch (s)
            {
                case "Ea": return "Estrela";
                case "Eb": return "Proto-estrela";
                case "Pc": return "Planetesimal";
                case "Pb": return "Proto-planeta";
                case "Pa": return "Planeta";
                case "La": return "Lua";
                default: return s;
            }
        }

        private GUIStyle estiloHud;
        private void OnGUI()
        {
            if (hudText != null) return;
            if (estiloHud == null) estiloHud = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 12, padding = new RectOffset(12, 12, 8, 8) };
            float w = 230f, h = string.IsNullOrEmpty(mensagemEventoHud) ? 92f : 110f;
            GUI.Box(new Rect(Screen.width - w - 16f, Screen.height - h - 16f, w, h),
                TextoHud() + (perseguir ? "\n[V] câmara: perseguição" : "\n[V] câmara: livre"), estiloHud);
        }

        // ===================================================================
        //  Explosão (colisão com a estrela, um planeta ou uma lua)
        // ===================================================================
        //  1. A nave desaparece e fica parada no ponto do embate.
        //  2. Nasce uma explosão feita com sistemas de partículas:
        //       clarão  -> uma partícula grande e branca, muito curta;
        //       fogo    -> bola de fogo amarela/laranja/vermelha;
        //       faíscas -> partículas rápidas e esticadas na direção do movimento;
        //       fumo    -> nuvem escura que cresce e desaparece devagar;
        //     e uma luz laranja que se apaga em ~0,6 s (ilumina o planeta ao lado).
        //  3. Passado tempoAteReiniciar, a nave volta ao estado inicial
        //     (o mesmo que já acontecia ao bater na estrela).
        private void Explodir(InterpretadorFase2.CorpoEstelarInfo corpo)
        {
            if (destruida) return;
            destruida = true;

            mensagemEventoHud = $"Destruída por {NomeCorpo(corpo.simbolo)}!";
            temporizadorAvisoHud = Mathf.Max(duracaoAvisoMorte, tempoAteReiniciar);

            // A explosão fica um pouco fora da superfície do corpo, do lado da nave
            Vector3 centro = corpo.transform.position;
            Vector3 normal = transform.position - centro;
            normal = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
            Vector3 pontoEmbate = centro + normal * (Mathf.Max(0.01f, corpo.raio) + 0.05f);

            velocidade = Vector3.zero;
            aceleracaoGravidadeAtual = Vector3.zero;
            propulsorLigado = false;

            if (visual != null) visual.gameObject.SetActive(false);
            if (setaGravidade != null) setaGravidade.enabled = false;
            if (rasto != null) rasto.emitting = false;

            CriarExplosao(pontoEmbate, normal);

            if (rotinaExplosao != null) StopCoroutine(rotinaExplosao);
            rotinaExplosao = StartCoroutine(ReiniciarDepoisDaExplosao());
        }

        private IEnumerator ReiniciarDepoisDaExplosao()
        {
            yield return new WaitForSeconds(tempoAteReiniciar);
            rotinaExplosao = null;   // para o ReiniciarEstado não parar esta rotina
            ReiniciarEstado();
        }

        private void CriarExplosao(Vector3 posicao, Vector3 normal)
        {
            float k = Mathf.Max(0.05f, escalaExplosao);

            var raiz = new GameObject("ExplosaoNave");
            raiz.transform.position = posicao;
            // Virada para fora do corpo: os pedaços saem para o lado da nave, não para dentro do planeta
            raiz.transform.rotation = Quaternion.LookRotation(normal);

            // Clarão inicial
            Rajada(raiz.transform, "Clarao", 1, new Vector2(0.12f, 0.12f), Vector2.zero, new Vector2(3.2f, 3.2f) * k,
                Color.white, VisualUtils.Hex("#fff4d0"), GradienteFogo(1f), true, 360f, 0f);

            // Bola de fogo
            Rajada(raiz.transform, "Fogo", 90, new Vector2(0.45f, 1.1f), new Vector2(0.6f, 2.6f) * k, new Vector2(0.35f, 0.9f) * k,
                VisualUtils.Hex("#ffd15c"), VisualUtils.Hex("#ff6a1f"), GradienteFogo(1f), true, 140f, 0.15f * k);

            // Faíscas rápidas
            var faiscas = Rajada(raiz.transform, "Faiscas", 70, new Vector2(0.5f, 1.3f), new Vector2(3.5f, 8f) * k, new Vector2(0.05f, 0.1f) * k,
                VisualUtils.Hex("#ffe9a8"), VisualUtils.Hex("#ff9a3c"), GradienteFogo(1f), true, 160f, 0.05f * k);
            var rendFaiscas = faiscas.GetComponent<ParticleSystemRenderer>();
            rendFaiscas.renderMode = ParticleSystemRenderMode.Stretch;
            rendFaiscas.velocityScale = 0.06f;
            rendFaiscas.lengthScale = 1f;

            // Fumo
            Rajada(raiz.transform, "Fumo", 28, new Vector2(1.2f, 2.3f), new Vector2(0.2f, 1f) * k, new Vector2(0.6f, 1.3f) * k,
                VisualUtils.Hex("#4a4038", 0.55f), VisualUtils.Hex("#1c1a1a", 0.45f), GradienteFumo(), false, 150f, 0.2f * k, true);

            // Luz do clarão (apaga-se sozinha)
            var goLuz = new GameObject("LuzExplosao");
            goLuz.transform.SetParent(raiz.transform, false);
            var luz = goLuz.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = VisualUtils.Hex("#ff9a3c");
            luz.range = 6f * k;
            luz.intensity = 0f;
            StartCoroutine(ApagarLuz(luz, 12f, 0.6f));

            Destroy(raiz, 3.5f);
        }

        private IEnumerator ApagarLuz(Light luz, float intensidadeInicial, float duracao)
        {
            float t = 0f;
            while (t < duracao && luz != null)
            {
                float f = 1f - t / duracao;
                luz.intensity = intensidadeInicial * f * f;
                t += Time.deltaTime;
                yield return null;
            }
            if (luz != null) luz.intensity = 0f;
        }

        /// <summary>Um sistema de partículas que dispara tudo de uma vez (burst) e não repete.</summary>
        private ParticleSystem Rajada(Transform pai, string nome, int quantidade, Vector2 vida, Vector2 velocidadeMinMax,
            Vector2 tamanho, Color corA, Color corB, Gradient corAoLongoDaVida, bool aditivo,
            float anguloCone, float raioForma, bool cresce = false)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(pai, false);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.2f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(vida.x, vida.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(velocidadeMinMax.x, velocidadeMinMax.y);
            main.startSize = new ParticleSystem.MinMaxCurve(tamanho.x, tamanho.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
            main.startColor = new ParticleSystem.MinMaxGradient(corA, corB);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = quantidade;

            var emissao = ps.emission;
            emissao.rateOverTime = 0f;
            emissao.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)quantidade) });

            // Cone largo virado para fora do corpo (360 = esfera)
            var forma = ps.shape;
            if (anguloCone >= 180f)
            {
                forma.shapeType = ParticleSystemShapeType.Sphere;
            }
            else
            {
                forma.shapeType = ParticleSystemShapeType.Cone;
                forma.angle = Mathf.Min(89f, anguloCone * 0.5f);
            }
            forma.radius = Mathf.Max(0.001f, raioForma);

            // As partículas travam ao longo da vida (a explosão "abre" e para)
            // (arrasto: quanto mais depressa, mais trava)
            var limite = ps.limitVelocityOverLifetime;
            limite.enabled = true;
            limite.limit = 1000f;   // sem limite rígido, só o arrasto
            limite.drag = 1.6f;
            limite.multiplyDragByParticleVelocity = true;

            var cor = ps.colorOverLifetime;
            cor.enabled = true;
            cor.color = new ParticleSystem.MinMaxGradient(corAoLongoDaVida);

            var tam = ps.sizeOverLifetime;
            tam.enabled = true;
            tam.size = cresce
                ? new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.6f))
                : new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.3f));

            go.GetComponent<ParticleSystemRenderer>().material = VisualUtils.MaterialParticulas(aditivo);
            ps.Play();
            return ps;
        }

        private static Gradient GradienteFogo(float alfa)
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(VisualUtils.Hex("#fff6d8"), 0f),
                    new GradientColorKey(VisualUtils.Hex("#ffb347"), 0.25f),
                    new GradientColorKey(VisualUtils.Hex("#e0401a"), 0.6f),
                    new GradientColorKey(VisualUtils.Hex("#3a1206"), 1f)
                },
                new[] { new GradientAlphaKey(alfa, 0f), new GradientAlphaKey(alfa * 0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        private static Gradient GradienteFumo()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // ===================================================================
        //  Visual "Interceptor"
        // ===================================================================
        private void ConstruirVisual()
        {
            visual = new GameObject("NaveVisual").transform;
            visual.SetParent(transform, false);
            visual.localScale = Vector3.one * escalaVisual;

            Material branco = MaterialLit(VisualUtils.Hex("#e6eaf1"), 0.75f, 0.1f);
            Material grafite = MaterialLit(VisualUtils.Hex("#2b3242"), 0.5f, 0.3f);
            Material metal = MaterialLit(VisualUtils.Hex("#9aa2b1"), 0.7f, 0.6f);
            Material ciano = MaterialEmissivo(VisualUtils.Hex("#5ad1ff"), 2.2f);
            Material vermelho = MaterialEmissivo(VisualUtils.Hex("#ff4a5a"), 4f);
            Material verde = MaterialEmissivo(VisualUtils.Hex("#46ff95"), 4f);

            // Fuselagem, nariz e cabine
            Parte(PrimitiveType.Sphere, "Fuselagem", new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(0.72f, 0.52f, 3.4f), branco);
            Parte(PrimitiveType.Sphere, "Nariz", new Vector3(0f, 0f, 1.55f), Vector3.zero, new Vector3(0.42f, 0.34f, 2.0f), branco);
            Parte(PrimitiveType.Sphere, "Cabine", new Vector3(0f, 0.2f, 0.55f), Vector3.zero, new Vector3(0.4f, 0.3f, 1.0f), ciano);

            // Asas em flecha, com pontas luminosas
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 rot = new Vector3(0f, 25f * lado, 0f);
                Parte(PrimitiveType.Cube, "Asa", new Vector3(0.95f * lado, -0.04f, -0.6f), rot, new Vector3(1.7f, 0.07f, 0.65f), grafite);
                Parte(PrimitiveType.Cube, "PontaAsa", new Vector3(1.72f * lado, -0.04f, -0.98f), rot, new Vector3(0.1f, 0.1f, 0.55f), ciano);

                // Motor, bocal e chama
                Vector3 posMotor = new Vector3(0.58f * lado, -0.04f, -0.85f);
                Parte(PrimitiveType.Cylinder, "Motor", posMotor, new Vector3(90f, 0f, 0f), new Vector3(0.38f, 0.72f, 0.38f), metal);
                Parte(PrimitiveType.Cylinder, "Bocal", posMotor + new Vector3(0f, 0f, -0.73f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.03f, 0.32f), ciano);
                motores.Add(CriarChama(posMotor + new Vector3(0f, 0f, -0.8f)));

                // Luzes de navegação: vermelha à esquerda (bombordo), verde à direita (estibordo)
                var luz = Parte(PrimitiveType.Sphere, lado < 0 ? "LuzBombordo" : "LuzEstibordo",
                    new Vector3(1.85f * lado, -0.04f, -1.15f), Vector3.zero, Vector3.one * 0.16f, lado < 0 ? vermelho : verde);
                if (lado < 0) luzBombordo = luz.GetComponent<Renderer>();
                else luzEstibordo = luz.GetComponent<Renderer>();
            }

            // Barbatana
            Parte(PrimitiveType.Cube, "Barbatana", new Vector3(0f, 0.38f, -1.15f), new Vector3(-25f, 0f, 0f), new Vector3(0.06f, 0.6f, 0.8f), grafite);

            // Rasto da trajetória
            rasto = gameObject.AddComponent<TrailRenderer>();
            rasto.time = duracaoRasto;
            rasto.minVertexDistance = 0.05f;
            rasto.widthMultiplier = 0.05f;
            rasto.material = MaterialLinha();
            rasto.colorGradient = Gradiente(VisualUtils.Hex("#7fd8ff"), 0.6f);

            // Seta da gravidade
            var goSeta = new GameObject("SetaGravidade");
            setaGravidade = goSeta.AddComponent<LineRenderer>();
            setaGravidade.useWorldSpace = true;
            setaGravidade.positionCount = 2;
            setaGravidade.material = MaterialLinha();
            setaGravidade.widthCurve = new AnimationCurve(new Keyframe(0f, 0.035f), new Keyframe(0.8f, 0.035f), new Keyframe(0.81f, 0.09f), new Keyframe(1f, 0f));
            setaGravidade.startColor = setaGravidade.endColor = VisualUtils.Hex("#ffcf5c");
        }

        private GameObject Parte(PrimitiveType tipo, string nome, Vector3 pos, Vector3 rot, Vector3 escala, Material mat)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(visual, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private ParticleSystem CriarChama(Vector3 posLocal)
        {
            var go = new GameObject("Chama");
            go.transform.SetParent(visual, false);
            go.transform.localPosition = posLocal;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // emite para trás

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.3f;
            main.startSpeed = 2.5f;
            main.startSize = 0.35f;
            main.startColor = VisualUtils.Hex("#8fe4ff");
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 300;

            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Cone;
            forma.angle = 6f;
            forma.radius = 0.08f;

            var cor = ps.colorOverLifetime;
            cor.enabled = true;
            cor.color = new ParticleSystem.MinMaxGradient(Gradiente(VisualUtils.Hex("#8fe4ff"), 1f));

            var tamanho = ps.sizeOverLifetime;
            tamanho.enabled = true;
            tamanho.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            go.GetComponent<ParticleSystemRenderer>().material = VisualUtils.MaterialParticulas(true);
            ps.Play();
            return ps;
        }

        // ===================================================================
        //  Materiais
        // ===================================================================
        private static Material MaterialLit(Color cor, float suavidade, float metalico)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            bool urp = sh != null;
            if (!urp) sh = Shader.Find("Standard");
            var m = new Material(sh);
            m.SetColor(urp ? "_BaseColor" : "_Color", cor);
            m.SetFloat(urp ? "_Smoothness" : "_Glossiness", suavidade);
            m.SetFloat("_Metallic", metalico);
            return m;
        }

        private static Material MaterialEmissivo(Color cor, float intensidade)
        {
            var m = MaterialLit(cor * 0.4f, 0.9f, 0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", cor * intensidade);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        private static Material MaterialLinha()
        {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            return new Material(sh);
        }

        private static Gradient Gradiente(Color cor, float alfaInicial)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(cor, 0.25f), new GradientColorKey(cor, 1f) },
                new[] { new GradientAlphaKey(alfaInicial, 0f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // ===================================================================
        //  Teclado (Input System ou Input antigo)
        // ===================================================================
        private static bool Tecla(string nome)
        {
#if ENABLE_INPUT_SYSTEM
            var k = ObterTecla(nome);
            return k != null && k.isPressed;
#else
            return Input.GetKey(nome);
#endif
        }

        private static bool TeclaCarregada(string nome)
        {
#if ENABLE_INPUT_SYSTEM
            var k = ObterTecla(nome);
            return k != null && k.wasPressedThisFrame;
#else
            return Input.GetKeyDown(nome);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static UnityEngine.InputSystem.Controls.KeyControl ObterTecla(string nome)
        {
            var kb = Keyboard.current;
            if (kb == null) return null;

            switch (nome)
            {
                case "w": return kb.wKey;
                case "s": return kb.sKey;
                case "a": return kb.aKey;
                case "d": return kb.dKey;
                case "q": return kb.qKey;
                case "e": return kb.eKey;
                case "r": return kb.rKey;
                case "f": return kb.fKey;
                case "c": return kb.cKey;
                case "v": return kb.vKey;
                case "n": return kb.nKey;
                case "x": return kb.xKey;
                case "space": return kb.spaceKey;
                case "up": return kb.upArrowKey;
                case "down": return kb.downArrowKey;
                case "left": return kb.leftArrowKey;
                case "right": return kb.rightArrowKey;
                default: return null;
            }
        }
#endif
    }
}