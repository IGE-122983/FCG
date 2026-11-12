// =====================================================================
//  Orbita.cs
//  Faz um objeto andar em círculo à volta do centro do seu objeto PAI.
//  Serve para os corpos à volta da estrela (M, N, P) e para as luas
//  à volta do planeta (basta a lua ser filha do planeta).
//
//  Exemplo:
//      var o = corpo.AddComponent<Orbita>();
//      o.raio = r * i;            // órbita i
//      o.velocidade = 20f;        // graus por segundo
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class Orbita : MonoBehaviour
    {
        [Tooltip("Distância ao centro do objeto pai.")]
        public float raio = 4f;

        [Tooltip("Velocidade angular em graus por segundo.")]
        public float velocidade = 20f;

        [Tooltip("Ângulo inicial em graus (para os corpos não começarem alinhados).")]
        public float faseInicial = 0f;

        [Tooltip("Inclinação do plano da órbita em graus (útil nas luas).")]
        public float inclinacao = 0f;

        private float angulo;

        private void Start()
        {
            angulo = faseInicial;
            AtualizarPosicao();
        }

        private void Update()
        {
            angulo += velocidade * Time.deltaTime;
            AtualizarPosicao();
        }

        private void AtualizarPosicao()
        {
            float a = angulo * Mathf.Deg2Rad;
            // ponto no círculo (plano XZ) ...
            Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * raio;
            // ... inclinado em torno do eixo X
            transform.localPosition = Quaternion.Euler(inclinacao, 0f, 0f) * p;
        }
    }
}
