// =====================================================================
//  Anel.cs  —  símbolo  D  (Disco planetário / anel)
//  Variação escolhida: V2 "Anel de rochas".
//
//  Centenas de pequenas rochas 3D irregulares a orbitar na órbita de
//  raio r·i. Mostra material sólido a juntar-se antes de formar o
//  planetesimal.
//
//  Para ser leve, todas as rochas usam a MESMA malha e o MESMO
//  material, e são desenhadas de uma só vez com GPU Instancing
//  (Graphics.DrawMeshInstanced). Cada rocha guarda só a sua matriz
//  (posição + rotação + escala) relativa ao anel.
//
//  Como usar:
//      var go = new GameObject("D");
//      go.AddComponent<Anel>().Configurar(r * i);
// =====================================================================
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    public class Anel : MonoBehaviour
    {
        [Header("Forma")]
        [Tooltip("Raio da órbita onde está o anel (r · i).")]
        public float raioOrbita = 4f;
        [Tooltip("Largura do anel (desvio do raio).")]
        public float largura = 0.3f;
        [Tooltip("Espessura vertical.")]
        public float espessura = 0.08f;

        [Header("Rochas")]
        [Range(1, 1023)] public int numeroRochas = 600;   // 1023 é o máximo por chamada de instancing
        public float tamanhoRocha = 0.12f;

        [Header("Animação")]
        [Tooltip("Velocidade de rotação do anel em graus por segundo.")]
        public float velocidade = 8f;

        private Mesh malha;
        private Material material;
        private Matrix4x4[] locais;    // matriz de cada rocha relativa ao anel
        private Matrix4x4[] mundo;     // matriz final (anel × rocha), recalculada a cada frame
        private bool construido = false;

        public void Configurar(float raio)
        {
            raioOrbita = raio;
            Construir();
        }

        private void Start()
        {
            if (!construido) Construir();
        }

        private void Construir()
        {
            // Uma rocha low-poly (faces planas), cor cinzento-acastanhada
            malha = VisualUtils.MalhaRocha(tamanhoRocha, 0.35f, Vector3.one, true);
            var tex = Texturas.Manchas("#9a8a78", new[] { "#7a6c5c", "#b0a08c" }, 60);
            material = VisualUtils.MaterialComLuz(tex, 0.05f);
            material.enableInstancing = true;

            locais = new Matrix4x4[numeroRochas];
            mundo = new Matrix4x4[numeroRochas];
            for (int i = 0; i < numeroRochas; i++)
            {
                float a = Random.Range(0f, 2f * Mathf.PI);
                float rr = raioOrbita + VisualUtils.Gauss() * largura;
                Vector3 pos = new Vector3(rr * Mathf.Cos(a), VisualUtils.Gauss() * espessura, rr * Mathf.Sin(a));
                Quaternion rot = Random.rotation;
                Vector3 esc = Vector3.one * Random.Range(0.4f, 1.6f);   // rochas de tamanhos variados
                locais[i] = Matrix4x4.TRS(pos, rot, esc);
            }
            construido = true;
        }

        private void Update()
        {
            if (!construido) return;

            // O anel roda inteiro sobre o eixo Y
            transform.Rotate(0f, -velocidade * Time.deltaTime, 0f, Space.Self);

            // Matriz final de cada rocha = matriz do anel no mundo × matriz local da rocha
            Matrix4x4 m = transform.localToWorldMatrix;
            for (int i = 0; i < locais.Length; i++) mundo[i] = m * locais[i];

            Graphics.DrawMeshInstanced(malha, 0, material, mundo, mundo.Length);
        }
    }
}
