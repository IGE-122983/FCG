using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Visual do planetesimal (símbolos M / Pc): rocha irregular low-poly iluminada pela estrela
    // rodeada por uma nuvem de poeira que roda em sentido contrário.
    public class Planetesimal : MonoBehaviour
    {
        private const float RaioReferencia = 0.8f;
        private static readonly string[] CoresPoeira = { "#cfc2a8", "#a99a80", "#e8dcc2" };

        [Tooltip("Raio aproximado da rocha em unidades do mundo.")]
        public float raio = 0.25f;

        [Tooltip("Número de grãos de poeira à volta.")]
        public int particulasPoeira = 500;

        private Transform rocha, poeira;
        private bool construido = false;

        private void Start()
        {
            if (!construido) Construir();
        }

        private void Update()
        {
            if (!construido) return;
            float dt = Time.deltaTime;
            rocha.Rotate(6f * dt, 23f * dt, 0f, Space.Self);
            poeira.Rotate(0f, -14f * dt, 0f, Space.Self);
        }

        public void Configurar(float raioRocha)
        {
            raio = raioRocha;
            Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);
            transform.localScale = Vector3.one * (raio / RaioReferencia);

            var goRocha = new GameObject("Rocha");
            goRocha.transform.SetParent(transform, false);
            goRocha.AddComponent<MeshFilter>().sharedMesh = VisualUtils.MalhaRocha(RaioReferencia, 0.3f, Vector3.one, true);
            var tex = Texturas.Manchas("#5a5048", new[] { "#3e3630", "#74685c" }, 80);
            goRocha.AddComponent<MeshRenderer>().sharedMaterial = VisualUtils.MaterialComLuz(tex, 0.05f);
            rocha = goRocha.transform;

            // Casca de poeira achatada entre 1.0 e 1.9 do raio de referência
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
    }
}
