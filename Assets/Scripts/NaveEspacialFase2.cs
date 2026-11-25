using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SistemaPlanetario.Fase2
{
    public class NaveEspacialFase2 : MonoBehaviour
    {
        [Header("Parâmetros Físicos (lidos da configuração)")]
        [SerializeField] private float massaNave = 1f;
        [SerializeField] private float constanteG = 0.01f;
        [Tooltip("Evita forças infinitas quando a nave fica muito próxima do centro de um corpo.")]
        [SerializeField] private float distanciaMinima = 0.25f;

        [Header("Controlo de Propulsão e Rotação")]
        [SerializeField] private float forcaPropulsao = 15f;
        [SerializeField] private float forcaLateralVertical = 10f;
        [SerializeField] private float velocidadeRotacaoDeg = 90f;
        [SerializeField] private float amortecimentoLinear = 0.05f;

        [Header("Estado Inicial")]
        [SerializeField] private Vector3 posicaoInicial = new Vector3(0f, 3f, -12f);
        [SerializeField] private Vector3 rotacaoInicialEuler = Vector3.zero;

        private Vector3 velocidade;
        private Vector3 aceleracaoGravidadeAtual;
        private readonly List<InterpretadorFase2.CorpoEstelarInfo> corposAtratores =
            new List<InterpretadorFase2.CorpoEstelarInfo>();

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
            {
                if (c != null && c.massa > 0f)
                    corposAtratores.Add(c);
            }
        }

        public void ReiniciarEstado()
        {
            transform.position = posicaoInicial;
            transform.rotation = Quaternion.Euler(rotacaoInicialEuler);
            velocidade = Vector3.zero;
            aceleracaoGravidadeAtual = Vector3.zero;
        }

        private void Start()
        {
            // Cria uma geometria simples caso a nave ainda não tenha mesh filho
            if (GetComponentInChildren<Renderer>() == null)
                CriarVisualPadrao();

            ReiniciarEstado();
        }

        private void Update()
        {
            LerRotacao(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            Vector3 forcaGraviticaTotal = CalcularForcaGravitacionalTotal();
            Vector3 forcaPropulsaoTotal = LerForcaPropulsao();

            aceleracaoGravidadeAtual = forcaGraviticaTotal / massaNave;
            Vector3 aceleracaoTotal = (forcaGraviticaTotal + forcaPropulsaoTotal) / massaNave;

            velocidade += aceleracaoTotal * dt;

            if (amortecimentoLinear > 0f)
                velocidade *= Mathf.Clamp01(1f - amortecimentoLinear * dt);

            transform.position += velocidade * dt;
        }

        private Vector3 CalcularForcaGravitacionalTotal()
        {
            Vector3 forcaTotal = Vector3.zero;
            Vector3 posNave = transform.position;

            for (int i = 0; i < corposAtratores.Count; i++)
            {
                InterpretadorFase2.CorpoEstelarInfo corpo = corposAtratores[i];
                if (corpo == null || corpo.massa <= 0f)
                    continue;

                Vector3 direcao = corpo.transform.position - posNave;
                float distSqr = direcao.sqrMagnitude;
                float minDist = Mathf.Max(distanciaMinima, corpo.raio * 0.5f);
                float minDistSqr = minDist * minDist;

                if (distSqr < minDistSqr)
                    distSqr = minDistSqr;

                float distancia = Mathf.Sqrt(distSqr);
                Vector3 versor = direcao / distancia;

                // F = G * (m_nave * m_corpo) / r^2
                float intensidade = constanteG * (massaNave * corpo.massa) / distSqr;
                forcaTotal += versor * intensidade;
            }

            return forcaTotal;
        }

        private Vector3 LerForcaPropulsao()
        {
            float frente = 0f;
            if (TeclaPressionada(KeyCode.W) || TeclaPressionada(KeyCode.UpArrow)) frente += 1f;
            if (TeclaPressionada(KeyCode.S) || TeclaPressionada(KeyCode.DownArrow)) frente -= 1f;

            float lateral = 0f;
            if (TeclaPressionada(KeyCode.D)) lateral += 1f;
            if (TeclaPressionada(KeyCode.A)) lateral -= 1f;

            float vertical = 0f;
            if (TeclaPressionada(KeyCode.Space)) vertical += 1f;
            if (TeclaPressionada(KeyCode.LeftControl) || TeclaPressionada(KeyCode.C)) vertical -= 1f;

            Vector3 direcaoLocal =
                transform.forward * (frente * forcaPropulsao) +
                transform.right * (lateral * forcaLateralVertical) +
                transform.up * (vertical * forcaLateralVertical);

            return direcaoLocal;
        }

        private void LerRotacao(float dt)
        {
            float yaw = 0f;   // rodar esquerda/direita (Q / E ou setas)
            if (TeclaPressionada(KeyCode.E) || TeclaPressionada(KeyCode.RightArrow)) yaw += 1f;
            if (TeclaPressionada(KeyCode.Q) || TeclaPressionada(KeyCode.LeftArrow)) yaw -= 1f;

            float pitch = 0f; // inclinar nariz cima/baixo (R / F)
            if (TeclaPressionada(KeyCode.F)) pitch += 1f;
            if (TeclaPressionada(KeyCode.R)) pitch -= 1f;

            float roll = 0f;  // rolar (Z / X)
            if (TeclaPressionada(KeyCode.Z)) roll += 1f;
            if (TeclaPressionada(KeyCode.X)) roll -= 1f;

            Vector3 rotacao = new Vector3(pitch, yaw, roll) * (velocidadeRotacaoDeg * dt);
            transform.Rotate(rotacao, Space.Self);
        }

        private static bool TeclaPressionada(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return false;

            switch (key)
            {
                case KeyCode.W: return kb.wKey.isPressed;
                case KeyCode.S: return kb.sKey.isPressed;
                case KeyCode.A: return kb.aKey.isPressed;
                case KeyCode.D: return kb.dKey.isPressed;
                case KeyCode.Q: return kb.qKey.isPressed;
                case KeyCode.E: return kb.eKey.isPressed;
                case KeyCode.R: return kb.rKey.isPressed;
                case KeyCode.F: return kb.fKey.isPressed;
                case KeyCode.Z: return kb.zKey.isPressed;
                case KeyCode.X: return kb.xKey.isPressed;
                case KeyCode.C: return kb.cKey.isPressed;
                case KeyCode.Space: return kb.spaceKey.isPressed;
                case KeyCode.LeftControl: return kb.leftCtrlKey.isPressed;
                case KeyCode.UpArrow: return kb.upArrowKey.isPressed;
                case KeyCode.DownArrow: return kb.downArrowKey.isPressed;
                case KeyCode.LeftArrow: return kb.leftArrowKey.isPressed;
                case KeyCode.RightArrow: return kb.rightArrowKey.isPressed;
                default: return false;
            }
#else
            return Input.GetKey(key);
#endif
        }

        private void CriarVisualPadrao()
        {
            GameObject corpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            corpo.name = "CascoNave";
            Destroy(corpo.GetComponent<Collider>());
            corpo.transform.SetParent(transform, false);
            corpo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            corpo.transform.localScale = new Vector3(0.3f, 0.5f, 0.3f);

            GameObject nariz = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            nariz.name = "CabineNave";
            Destroy(nariz.GetComponent<Collider>());
            nariz.transform.SetParent(transform, false);
            nariz.transform.localPosition = new Vector3(0f, 0.08f, 0.35f);
            nariz.transform.localScale = Vector3.one * 0.22f;
        }
    }
}