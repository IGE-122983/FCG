using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Visual do proto-planeta (símbolos N / Pb): crosta escura iluminada pela estrela com
    // textura emissiva de fendas de lava visíveis no lado noturno e halo de calor.
    public class ProtoPlaneta : MonoBehaviour
    {
        private const float RaioReferencia = 1.5f;

        [Tooltip("Raio em unidades do mundo.")]
        public float raio = 0.45f;

        [Tooltip("Intensidade do brilho das fendas de lava.")]
        public float intensidadeLava = 1.5f;

        private Transform superficie;
        private bool construido = false;

        private void Start()
        {
            if (!construido) Construir();
        }

        private void Update()
        {
            if (construido) superficie.Rotate(0f, 14f * Time.deltaTime, 0f, Space.Self);
        }

        public void Configurar(float raioCorpo)
        {
            raio = raioCorpo;
            Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);
            transform.localScale = Vector3.one * (raio / RaioReferencia);

            var crosta = Texturas.Manchas("#2a1a14", new[] { "#3a2418", "#4a2a1a" }, 160);
            var fendas = Texturas.SoFendas("#ff7a20");

            var mat = VisualUtils.MaterialComLuz(crosta, 0.1f, fendas, intensidadeLava);
            superficie = VisualUtils.CriarEsfera(transform, "Superficie", RaioReferencia, mat).transform;

            VisualUtils.CriarBrilho(transform, "Calor", VisualUtils.Hex("#ff5a1a", 0.15f), 4.5f);

            construido = true;
        }
    }
}
