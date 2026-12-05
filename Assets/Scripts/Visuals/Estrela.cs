// =====================================================================
//  Estrela.cs  —  símbolo  e  (Estrela madura)
//  Variação escolhida: V1 "Sol clássico".
//
//  Composição:
//    1. Superfície : esfera branco-amarela SEM iluminação, com
//                    granulação suave (manchas claras e douradas).
//    2. Brilho     : dois halos — um intenso e próximo, outro largo e
//                    fraco — que dão a sensação de luz forte.
//    3. Luz        : Point Light branca-quente que ilumina os planetas,
//                    luas e rochas (é a fonte de luz do sistema).
//
//  Distingue-se da proto-estrela por ser maior, mais clara (quase
//  branca) e muito mais brilhante.
//  Dica: com Bloom (Post Processing / Volume no URP) fica ainda melhor.
//
//  Como usar:
//      var go = new GameObject("e");
//      go.AddComponent<Estrela>().Configurar(1.1f);
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class Estrela : MonoBehaviour
    {
        [Tooltip("Raio da estrela em unidades do mundo.")]
        public float raio = 1.1f;

        [Tooltip("Intensidade da luz que ilumina o sistema.")]
        public float intensidadeLuz = 2.5f;

        [Tooltip("Alcance da luz (deve cobrir a órbita mais afastada).")]
        public float alcanceLuz = 100f;

        private const float RaioReferencia = 2f;

        private Transform superficie;
        private Light luz;
        private bool construida = false;

        /// <summary>A luz pontual da estrela (pode ser null antes de Construir).</summary>
        public Light Luz => luz;

        /// <summary>
        /// Ajusta a luz para chegar com força suficiente ao corpo mais afastado.
        /// No URP a luz pontual cai com 1/d², por isso a intensidade é proporcional
        /// a d² do corpo mais afastado: o lado de dia fica claro em todos os planetas
        /// e o lado de noite fica escuro (só a luz ambiente fraca).
        /// </summary>
        public void AjustarLuz(float distanciaMaisAfastada, float iluminanciaNaBorda)
        {
            if (luz == null) return;
            float d = Mathf.Max(1f, distanciaMaisAfastada);
            luz.intensity = iluminanciaNaBorda * d * d;
            // Alcance bem maior do que d: no limite do alcance a luz é cortada suavemente
            luz.range = d * 2.5f;
            luz.shadows = LightShadows.None;
        }

        public void Configurar(float raioEstrela)
        {
            raio = raioEstrela;
            Construir();
        }

        private void Start()
        {
            if (!construida) Construir();
        }

        private void Construir()
        {
            VisualUtils.LimparFilhos(transform);
            transform.localScale = Vector3.one * (raio / RaioReferencia);

            // ---- 1. Superfície com granulação ----
            var tex = Texturas.Manchas("#fff0b8", new[] { "#ffd070", "#ffffff", "#ffe090" }, 400);
            superficie = VisualUtils.CriarEsfera(transform, "Superficie", RaioReferencia,
                VisualUtils.MaterialSemLuz(tex, Color.white)).transform;

            // ---- 2. Halos ----
            VisualUtils.CriarBrilho(transform, "BrilhoProximo", VisualUtils.Hex("#ffd27a", 0.85f), 11f);
            VisualUtils.CriarBrilho(transform, "BrilhoLargo", VisualUtils.Hex("#ffaa33", 0.22f), 24f);

            // ---- 3. Luz do sistema ----
            var goLuz = new GameObject("Luz");
            goLuz.transform.SetParent(transform, false);
            luz = goLuz.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = VisualUtils.Hex("#fff1d6");
            luz.intensity = intensidadeLuz;
            luz.range = alcanceLuz;

            construida = true;
        }

        private void Update()
        {
            if (construida) superficie.Rotate(0f, 3f * Time.deltaTime, 0f, Space.Self);
        }
    }
}
