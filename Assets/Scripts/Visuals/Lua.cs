// =====================================================================
//  Lua.cs  —  símbolo  l  (Lua)
//  Variação escolhida: V1 "Cinzenta com crateras".
//
//  Uma pequena esfera cinzenta com crateras, iluminada pela estrela.
//  A lua tem de ser FILHA do corpo que a antecede na palavra (é isso
//  que o "[" do L-System indica). O movimento à volta desse corpo é
//  feito pelo componente Orbita, que este script adiciona sozinho.
//
//  Como usar (dentro de um ramo [ ], com "pai" = corpo no topo da pilha):
//      var go = new GameObject("l");
//      go.transform.SetParent(pai, false);
//      go.AddComponent<Lua>().Configurar(0.13f, 1.25f, indiceLua);
//  indiceLua = 0 para a 1.ª lua do corpo, 1 para a 2.ª, etc.
//  (cada lua fica a uma distância, velocidade e inclinação diferentes)
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class Lua : MonoBehaviour
    {
        [Tooltip("Raio da lua em unidades do mundo.")]
        public float raio = 0.13f;

        [Tooltip("Distância ao centro do corpo pai (para a 1.ª lua).")]
        public float distancia = 1.25f;

        [Tooltip("0 = 1.ª lua do corpo, 1 = 2.ª, ...")]
        public int indice = 0;

        [Header("Animação")]
        [Tooltip("Na Fase 1 roda sozinho; na Fase 2 fica a false porque o AnimadorOrbitalFase2 controla α em torno de u.")]
        public bool rotacaoAutomatica = true;

        private Transform superficie;
        private bool construida = false;

        public void Configurar(float raioLua, float distanciaPai, int indiceLua)
        {
            raio = raioLua;
            distancia = distanciaPai;
            indice = indiceLua;
            Construir();
        }

        private void Start()
        {
            if (!construida) Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);

            // ---- Esfera com crateras ----
            var tex = Texturas.Crateras("#9a9a9a", "#5a5a5a", "#c8c8c8", 50);
            superficie = VisualUtils.CriarEsfera(transform, "Superficie", raio,
                VisualUtils.MaterialComLuz(tex, 0.05f)).transform;

            // ---- Órbita à volta do pai ----
            // Cada lua seguinte fica mais longe, mais lenta, com outra inclinação
            // e começa do lado oposto, para não se sobreporem.
            var orbita = GetComponent<Orbita>();
            if (orbita == null) orbita = gameObject.AddComponent<Orbita>();
            orbita.raio = distancia + indice * 0.35f;
            orbita.velocidade = 70f - indice * 30f;
            orbita.faseInicial = indice * 180f;
            orbita.inclinacao = indice % 2 == 0 ? -12f : 20f;

            construida = true;
        }

        private void Update()
        {
            if (construida && rotacaoAutomatica) superficie.Rotate(0f, 30f * Time.deltaTime, 0f, Space.Self);
        }
    }
}
