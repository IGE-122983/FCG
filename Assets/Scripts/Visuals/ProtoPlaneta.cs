// =====================================================================
//  ProtoPlaneta.cs  —  símbolo  N  (Proto-planeta)
//  Variação escolhida: V1 "Bola de magma".
//
//  Composição:
//    1. Superfície : esfera COM iluminação, crosta escura, e uma
//                    textura de EMISSÃO só com fendas laranja: as
//                    fendas brilham mesmo no lado de noite (lava).
//    2. Brilho     : halo laranja muito fraco (calor).
//
//  Tamanho médio (M < N < P). Construído com raio de referência 1.5
//  e escalado para o raio pedido.
//
//  Como usar:
//      var go = new GameObject("N");
//      go.AddComponent<ProtoPlaneta>().Configurar(0.45f);
//      go.AddComponent<Orbita>().raio = r * i;
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class ProtoPlaneta : MonoBehaviour
    {
        [Tooltip("Raio em unidades do mundo.")]
        public float raio = 0.45f;

        [Tooltip("Intensidade do brilho das fendas de lava.")]
        public float intensidadeLava = 1.5f;

        [Header("Animação")]
        [Tooltip("Na Fase 1 roda sozinho; na Fase 2 fica a false porque o AnimadorOrbitalFase2 controla α em torno de u.")]
        public bool rotacaoAutomatica = true;

        private const float RaioReferencia = 1.5f;

        private Transform superficie;
        private bool construido = false;

        public void Configurar(float raioCorpo)
        {
            raio = raioCorpo;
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

            // Crosta escura (textura de cor) + fendas laranja (textura de EMISSÃO).
            // Como a emissão é somada à cor, as fendas aparecem a brilhar
            // por cima da crosta, tanto no lado de dia como no de noite.
            var crosta = Texturas.Manchas("#2a1a14", new[] { "#3a2418", "#4a2a1a" }, 160);
            var fendas = Texturas.SoFendas("#ff7a20");

            var mat = VisualUtils.MaterialComLuz(crosta, 0.1f, fendas, intensidadeLava);
            superficie = VisualUtils.CriarEsfera(transform, "Superficie", RaioReferencia, mat).transform;

            VisualUtils.CriarBrilho(transform, "Calor", VisualUtils.Hex("#ff5a1a", 0.15f), 4.5f);

            construido = true;
        }

        private void Update()
        {
            if (construido && rotacaoAutomatica) superficie.Rotate(0f, 14f * Time.deltaTime, 0f, Space.Self);
        }
    }
}
