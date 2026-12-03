// =====================================================================
//  Planetesimal.cs  —  símbolo  M  (Planetesimal)
//  Variação escolhida: V5 "Rocha com poeira".
//
//  Composição:
//    1. Rocha  : malha irregular de faces planas, escura, iluminada pela
//                estrela. É o corpo mais pequeno (M < N < P).
//    2. Poeira : pequena nuvem de grãos (cores do anel D) que ainda
//                não colou à rocha. Roda no sentido contrário, o que
//                liga visualmente este passo ao anel anterior.
//
//  Construído na escala de referência (rocha com raio 0.8) e depois
//  escalado para o raio pedido.
//
//  Como usar:
//      var go = new GameObject("M");
//      go.AddComponent<Planetesimal>().Configurar(0.25f);
//      // e para o pôr em órbita: go.AddComponent<Orbita>().raio = r * i;
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class Planetesimal : MonoBehaviour
    {
        [Tooltip("Raio aproximado da rocha em unidades do mundo.")]
        public float raio = 0.25f;

        [Tooltip("Número de grãos de poeira à volta.")]
        public int particulasPoeira = 500;

        [Header("Animação")]
        [Tooltip("Na Fase 1 roda sozinho; na Fase 2 fica a false porque o AnimadorOrbitalFase2 controla α em torno de u.")]
        public bool rotacaoAutomatica = true;

        private const float RaioReferencia = 0.8f;
        private static readonly string[] CoresPoeira = { "#cfc2a8", "#a99a80", "#e8dcc2" };

        private Transform rocha, poeira;
        private bool construido = false;

        public void Configurar(float raioRocha)
        {
            raio = raioRocha;
            Construir();
        }

        private void Start()
        {
            if (!construido) Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);
            transform.localScale = Vector3.one * (raio / RaioReferencia);

            // ---- 1. Rocha ----
            var goRocha = new GameObject("Rocha");
            goRocha.transform.SetParent(transform, false);
            goRocha.AddComponent<MeshFilter>().sharedMesh = VisualUtils.MalhaRocha(RaioReferencia, 0.3f, Vector3.one, true);
            var tex = Texturas.Manchas("#5a5048", new[] { "#3e3630", "#74685c" }, 80);
            goRocha.AddComponent<MeshRenderer>().sharedMaterial = VisualUtils.MaterialComLuz(tex, 0.05f);
            rocha = goRocha.transform;

            // ---- 2. Poeira (casca entre 1.0 e 1.9 do raio de referência, achatada) ----
            var ps = VisualUtils.CriarSistema(transform, "Poeira", VisualUtils.MaterialParticulas(true), particulasPoeira);
            var p = new ParticleSystem.Particle[particulasPoeira];
            for (int i = 0; i < particulasPoeira; i++)
            {
                Vector3 dir = new Vector3(VisualUtils.Gauss(), VisualUtils.Gauss() * 0.5f, VisualUtils.Gauss()).normalized;
                Vector3 pos = dir * Random.Range(1f, 1.9f);
                Color cor = VisualUtils.Hex(CoresPoeira[Random.Range(0, CoresPoeira.Length)], 0.7f);
                p[i] = VisualUtils.Particula(pos, cor, 0.025f);
            }
            VisualUtils.Preencher(ps, p);
            poeira = ps.transform;

            construido = true;
        }

        private void Update()
        {
            if (!construido || !rotacaoAutomatica) return;
            float dt = Time.deltaTime;
            rocha.Rotate(6f * dt, 23f * dt, 0f, Space.Self);   // cambalhota lenta
            poeira.Rotate(0f, -14f * dt, 0f, Space.Self);      // poeira no sentido contrário
        }
    }
}
