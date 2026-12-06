using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Visual da estrela madura (símbolos e / Ea): superfície sem iluminação com granulação,
    // dois halos de brilho aditivo e uma Point Light que ilumina o sistema planetário.
    public class Estrela : MonoBehaviour
    {
        private const float RaioReferencia = 2f;

        [Tooltip("Raio da estrela em unidades do mundo.")]
        public float raio = 1.1f;

        [Tooltip("Intensidade da luz que ilumina o sistema.")]
        public float intensidadeLuz = 2.5f;

        [Tooltip("Alcance da luz (deve cobrir a órbita mais afastada).")]
        public float alcanceLuz = 100f;

        private Transform superficie;
        private Light luz;
        private bool construida = false;

        /// <summary>A luz pontual da estrela (pode ser null antes de Construir).</summary>
        public Light Luz => luz;

        private void Start()
        {
            if (!construida) Construir();
        }

        private void Update()
        {
            if (construida) superficie.Rotate(0f, 3f * Time.deltaTime, 0f, Space.Self);
        }

        /// <summary>
        /// Ajusta a luz da estrela (chamado pela IluminacaoSistemaFase2 em cada passo) para compensar
        /// a atenuação 1/d² da luz pontual no URP.
        /// </summary>
        public void AjustarLuz(float intensidade, float alcance)
        {
            if (luz == null) return;
            luz.intensity = Mathf.Max(0f, intensidade);
            luz.range = Mathf.Max(1f, alcance);
            luz.shadows = LightShadows.None;
        }

        public void Configurar(float raioEstrela)
        {
            raio = raioEstrela;
            Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);
            transform.localScale = Vector3.one * (raio / RaioReferencia);

            var tex = Texturas.Manchas("#fff0b8", new[] { "#ffd070", "#ffffff", "#ffe090" }, 400);
            superficie = VisualUtils.CriarEsfera(transform, "Superficie", RaioReferencia,
                VisualUtils.MaterialSemLuz(tex, Color.white)).transform;

            VisualUtils.CriarBrilho(transform, "BrilhoProximo", VisualUtils.Hex("#ffd27a", 0.85f), 11f);
            VisualUtils.CriarBrilho(transform, "BrilhoLargo", VisualUtils.Hex("#ffaa33", 0.22f), 24f);

            var goLuz = new GameObject("Luz");
            goLuz.transform.SetParent(transform, false);
            luz = goLuz.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = VisualUtils.Hex("#fff1d6");
            luz.intensity = intensidadeLuz;
            luz.range = alcanceLuz;

            construida = true;
        }
    }
}
