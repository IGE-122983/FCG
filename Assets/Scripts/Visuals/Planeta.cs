// =====================================================================
//  Planeta.cs  —  símbolo  P  (Planeta)
//  Variação escolhida: V1 "Terrestre".
//
//  Composição:
//    1. Superfície : oceanos, continentes e calotes polares (com luz).
//    2. Nuvens     : esfera um pouco maior, transparente, que roda um
//                    pouco mais depressa do que a superfície.
//    3. Atmosfera  : esfera ainda maior com o shader Atmosfera
//                    (brilho azul na borda, efeito Fresnel).
//
//  IMPORTANTE para as luas: só os filhos "Superficie" e "Nuvens" rodam.
//  O objeto principal do planeta NÃO roda, por isso as luas podem ser
//  filhas dele sem andarem às voltas com a rotação do planeta.
//
//  Construído com raio de referência 1.8 e escalado para o raio pedido.
//
//  Como usar:
//      var go = new GameObject("P");
//      go.AddComponent<Planeta>().Configurar(0.7f);
//      go.AddComponent<Orbita>().raio = r * i;
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class Planeta : MonoBehaviour
    {
        [Tooltip("Raio em unidades do mundo.")]
        public float raio = 0.7f;

        [Tooltip("Cor da atmosfera na borda.")]
        public Color corAtmosfera = new Color(0.35f, 0.63f, 1f, 1f);

        [Header("Animação")]
        [Tooltip("Na Fase 1 roda sozinho; na Fase 2 fica a false porque o AnimadorOrbitalFase2 controla α em torno de u.")]
        public bool rotacaoAutomatica = true;

        private const float RaioReferencia = 1.8f;

        private Transform superficie, nuvens;
        private bool construido = false;

        public void Configurar(float raioPlaneta)
        {
            raio = raioPlaneta;
            Construir();
        }

        private void Start()
        {
            if (!construido) Construir();
        }

        private void Construir()
        {
            // Apaga só os filhos visuais; as luas (que têm o componente Lua) ficam
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var filho = transform.GetChild(i);
                if (filho.GetComponent<Lua>() == null) Destroy(filho.gameObject);
            }

            // A escala é aplicada a um objeto "Visual" e não ao planeta,
            // para não alterar a distância a que as luas orbitam.
            var visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            visual.localScale = Vector3.one * (raio / RaioReferencia);

            // ---- 1. Superfície ----
            superficie = VisualUtils.CriarEsfera(visual, "Superficie", RaioReferencia,
                VisualUtils.MaterialComLuz(Texturas.Terra(), 0.2f)).transform;

            // ---- 2. Nuvens ----
            nuvens = VisualUtils.CriarEsfera(visual, "Nuvens", RaioReferencia * 1.022f,
                VisualUtils.MaterialComLuz(Texturas.Nuvens(), 0.1f, null, 1f, true)).transform;

            // ---- 3. Atmosfera ----
            Shader sh = Shader.Find("SistemaPlanetario/Atmosfera");
            if (sh != null)
            {
                var mat = new Material(sh);
                mat.SetColor("_Cor", corAtmosfera);
                VisualUtils.CriarEsfera(visual, "Atmosfera", RaioReferencia * 1.067f, mat);
            }
            else
            {
                Debug.LogWarning("Planeta: shader SistemaPlanetario/Atmosfera não encontrado (pasta Comum/Resources).");
            }

            construido = true;
        }

        private void Update()
        {
            if (!construido || !rotacaoAutomatica) return;
            float dt = Time.deltaTime;
            superficie.Rotate(0f, 9f * dt, 0f, Space.Self);
            nuvens.Rotate(0f, 11.5f * dt, 0f, Space.Self);
        }
    }
}
