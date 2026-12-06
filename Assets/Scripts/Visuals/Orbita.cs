using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Movimento circular inclinado em torno do objeto pai, usado na Fase 1 por planetas e luas.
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
        private bool anguloDefinido = false;

        /// <summary>
        /// Ângulo atual em graus; as transições copiam-no para manter a continuidade da órbita
        /// entre passos consecutivos.
        /// </summary>
        public float Angulo
        {
            get { return angulo; }
            set { angulo = value; anguloDefinido = true; AtualizarPosicao(); }
        }

        private void Start()
        {
            if (!anguloDefinido) angulo = faseInicial;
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
            Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * raio;
            transform.localPosition = Quaternion.Euler(inclinacao, 0f, 0f) * p;
        }
    }
}
