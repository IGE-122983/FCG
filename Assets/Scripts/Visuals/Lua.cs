using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Visual de uma lua cinzenta com crateras (símbolos l / La); configura automaticamente uma Orbita
    // em torno do corpo pai com distância, velocidade e inclinação diferenciadas por índice.
    public class Lua : MonoBehaviour
    {
        [Tooltip("Raio da lua em unidades do mundo.")]
        public float raio = 0.13f;

        [Tooltip("Distância ao centro do corpo pai (para a 1.ª lua).")]
        public float distancia = 1.25f;

        [Tooltip("0 = 1.ª lua do corpo, 1 = 2.ª, ...")]
        public int indice = 0;

        private Transform superficie;
        private bool construida = false;

        private void Start()
        {
            if (!construida) Construir();
        }

        private void Update()
        {
            if (construida) superficie.Rotate(0f, 30f * Time.deltaTime, 0f, Space.Self);
        }

        public void Configurar(float raioLua, float distanciaPai, int indiceLua)
        {
            raio = raioLua;
            distancia = distanciaPai;
            indice = indiceLua;
            Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);

            var tex = Texturas.Crateras("#9a9a9a", "#5a5a5a", "#c8c8c8", 50);
            superficie = VisualUtils.CriarEsfera(transform, "Superficie", raio,
                VisualUtils.MaterialComLuz(tex, 0.05f)).transform;

            // Cada lua seguinte fica mais afastada, mais lenta, com inclinação alternada e fase oposta
            var orbita = GetComponent<Orbita>();
            if (orbita == null) orbita = gameObject.AddComponent<Orbita>();
            orbita.raio = distancia + indice * 0.35f;
            orbita.velocidade = 70f - indice * 30f;
            orbita.faseInicial = indice * 180f;
            orbita.inclinacao = indice % 2 == 0 ? -12f : 20f;

            construida = true;
        }
    }
}
