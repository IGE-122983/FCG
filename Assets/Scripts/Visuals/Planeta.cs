using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Visual do planeta terrestre (símbolos P / Pa): superfície com continentes e oceanos,
    // camada transparente de nuvens e esfera exterior com o shader Fresnel de atmosfera.
    public class Planeta : MonoBehaviour
    {
        private const float RaioReferencia = 1.8f;

        [Tooltip("Raio em unidades do mundo.")]
        public float raio = 0.7f;

        [Tooltip("Cor da atmosfera na borda.")]
        public Color corAtmosfera = new Color(0.35f, 0.63f, 1f, 1f);

        private Transform superficie, nuvens;
        private bool construido = false;

        private void Start()
        {
            if (!construido) Construir();
        }

        private void Update()
        {
            if (!construido) return;
            float dt = Time.deltaTime;
            superficie.Rotate(0f, 9f * dt, 0f, Space.Self);
            nuvens.Rotate(0f, 11.5f * dt, 0f, Space.Self);
        }

        public void Configurar(float raioPlaneta)
        {
            raio = raioPlaneta;
            Construir();
        }

        private void Construir()
        {
            // Apaga apenas os filhos visuais, preservando eventuais luas filhas deste planeta
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var filho = transform.GetChild(i);
                if (filho.GetComponent<Lua>() == null) Destroy(filho.gameObject);
            }

            // A escala é aplicada ao filho "Visual" (não ao planeta) para não alterar a órbita das luas
            var visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            visual.localScale = Vector3.one * (raio / RaioReferencia);

            superficie = VisualUtils.CriarEsfera(visual, "Superficie", RaioReferencia,
                VisualUtils.MaterialComLuz(Texturas.Terra(), 0.2f)).transform;

            nuvens = VisualUtils.CriarEsfera(visual, "Nuvens", RaioReferencia * 1.022f,
                VisualUtils.MaterialComLuz(Texturas.Nuvens(), 0.1f, null, 1f, true)).transform;

            Shader sh = Shader.Find("SistemaPlanetario/Atmosfera");
            if (sh != null)
            {
                var mat = new Material(sh);
                mat.SetColor("_Cor", corAtmosfera);
                VisualUtils.CriarEsfera(visual, "Atmosfera", RaioReferencia * 1.067f, mat);
            }
            else
            {
                Debug.LogWarning("Planeta: shader SistemaPlanetario/Atmosfera não encontrado (verificar Always Included Shaders).");
            }

            construido = true;
        }
    }
}
