using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SistemaPlanetario.Fase2
{
    // =====================================================================
    //  LinhasOrbitaFase2.cs  —  linha da órbita de cada planeta e lua
    //
    //  Em cada passo desenha um círculo (LineRenderer fechado) por cada
    //  corpo que orbita: planetesimais, proto-planetas, planetas e luas.
    //
    //  A órbita de um corpo é a rotação do seu pivot em torno do eixo y do
    //  referencial (ver AnimadorOrbitalFase2), com o corpo à distância da
    //  posição da tartaruga. Por isso o círculo é desenhado no espaço local
    //  do referencial, rodando essa posição em torno de y. Como a linha é
    //  filha do referencial, as órbitas das luas acompanham o planeta.
    //
    //  Tecla O: mostra / esconde as órbitas.
    //  É adicionado automaticamente pelo SimulacaoFase2 (não é preciso mexer
    //  na cena). As linhas são destruídas com o passo.
    // =====================================================================
    public class LinhasOrbitaFase2 : MonoBehaviour
    {
        [Header("Órbitas")]
        [Tooltip("Mostrar as linhas das órbitas (tecla O alterna).")]
        [SerializeField] private bool mostrarOrbitas = true;
        [Tooltip("Número de segmentos de cada círculo.")]
        [SerializeField] private int segmentos = 128;
        [Tooltip("Espessura da linha dos planetas.")]
        [SerializeField] private float larguraPlaneta = 0.025f;
        [Tooltip("Espessura da linha das luas.")]
        [SerializeField] private float larguraLua = 0.015f;
        [SerializeField] private Color corPlaneta = new Color(0.55f, 0.80f, 1f, 0.35f);
        [SerializeField] private Color corLua = new Color(0.85f, 0.85f, 0.95f, 0.22f);

        private InterpretadorFase2.PassoCena passoAtual;
        private Material material;

        public bool MostrarOrbitas
        {
            get => mostrarOrbitas;
            set { mostrarOrbitas = value; AplicarVisibilidade(); }
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var teclado = Keyboard.current;
            if (teclado != null && teclado.oKey.wasPressedThisFrame)
                MostrarOrbitas = !mostrarOrbitas;
#else
            if (Input.GetKeyDown(KeyCode.O))
                MostrarOrbitas = !mostrarOrbitas;
#endif
        }

        /// <summary>Chamado sempre que o passo é reconstruído.</summary>
        public void CriarParaPasso(InterpretadorFase2.PassoCena passo)
        {
            passoAtual = passo;
            if (passo == null) return;

            foreach (var corpo in passo.corposComMassa)
            {
                if (corpo == null || corpo.pivotOrbita == null) continue;

                Transform referencial = corpo.pivotOrbita.parent;
                if (referencial == null) continue;

                // Posição do corpo no pivot = posição da tartaruga (raio da órbita no plano xz)
                Vector3 offset = corpo.transform.localPosition;
                float raio = new Vector2(offset.x, offset.z).magnitude;
                if (raio < 0.01f) continue;   // corpo no centro do referencial: não orbita

                bool lua = corpo.simbolo == "La";
                CriarLinha(referencial, corpo.pivotOrbita.localPosition, offset,
                           lua ? larguraLua : larguraPlaneta, lua ? corLua : corPlaneta);
            }

            AplicarVisibilidade();
        }

        private void CriarLinha(Transform referencial, Vector3 centro, Vector3 offset, float largura, Color cor)
        {
            var go = new GameObject("LinhaOrbita");
            go.transform.SetParent(referencial, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            var linha = go.AddComponent<LineRenderer>();
            linha.useWorldSpace = false;
            linha.loop = true;
            linha.positionCount = Mathf.Max(16, segmentos);
            linha.widthMultiplier = largura;
            linha.material = MaterialLinha();
            linha.startColor = linha.endColor = cor;
            linha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            linha.receiveShadows = false;

            int n = linha.positionCount;
            for (int i = 0; i < n; i++)
            {
                float ang = 360f * i / n;
                linha.SetPosition(i, centro + Quaternion.AngleAxis(ang, Vector3.up) * offset);
            }
        }

        private void AplicarVisibilidade()
        {
            if (passoAtual == null || passoAtual.raiz == null) return;
            foreach (var l in passoAtual.raiz.GetComponentsInChildren<LineRenderer>(true))
                if (l.gameObject.name == "LinhaOrbita")
                    l.enabled = mostrarOrbitas;
        }

        private Material MaterialLinha()
        {
            if (material == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
                material = new Material(sh);
            }
            return material;
        }
    }
}
