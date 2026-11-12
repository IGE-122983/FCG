// =====================================================================
//  VisualUtils.cs
//  Funções partilhadas por todos os elementos visuais do sistema
//  planetário (nuvem, disco, anéis, etc.).
//
//  - Gera em código a textura "bola suave" usada pelas partículas
//    (assim não é preciso importar nenhuma imagem).
//  - Cria materiais de partículas transparentes que funcionam tanto
//    no pipeline Built-in como no URP.
//  - Cria sistemas de partículas "estáticos": em vez de emitirem
//    partículas ao longo do tempo, recebem de uma vez as posições que
//    calculamos (é o que precisamos para desenhar formas como uma
//    nuvem ou um disco).
// =====================================================================
using UnityEngine;
using UnityEngine.Rendering;

namespace SistemaPlanetario.Visuais
{
    public static class VisualUtils
    {
        // ---------------------------------------------------------------
        // Textura suave (círculo branco que se desvanece para as bordas)
        // ---------------------------------------------------------------
        private static Texture2D texturaSuave;

        /// <summary>Textura partilhada; é criada só na primeira utilização.</summary>
        public static Texture2D TexturaSuave
        {
            get
            {
                if (texturaSuave == null) texturaSuave = CriarTexturaSuave(64);
                return texturaSuave;
            }
        }

        private static Texture2D CriarTexturaSuave(int tamanho)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float centro = (tamanho - 1) / 2f;

            for (int y = 0; y < tamanho; y++)
            {
                for (int x = 0; x < tamanho; x++)
                {
                    // distância ao centro, normalizada entre 0 (centro) e 1 (borda)
                    float d = Mathf.Sqrt((x - centro) * (x - centro) + (y - centro) * (y - centro)) / centro;
                    float alfa = Mathf.Clamp01(1f - d);
                    alfa = alfa * alfa;                       // queda suave (quadrática)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alfa));
                }
            }
            tex.Apply();
            return tex;
        }

        // ---------------------------------------------------------------
        // Material de partículas
        // ---------------------------------------------------------------
        /// <summary>
        /// Cria um material transparente para partículas.
        /// aditivo = true  -> as cores somam-se (brilho, gás luminoso).
        /// aditivo = false -> mistura normal (poeira, fumo opaco).
        /// Tenta primeiro o shader do URP e, se não existir, o do Built-in.
        /// </summary>
        public static Material MaterialParticulas(bool aditivo)
        {
            string[] shaders =
            {
                "Universal Render Pipeline/Particles/Unlit", // projetos URP
                "Particles/Standard Unlit",                  // projetos Built-in
                "Legacy Shaders/Particles/Additive",         // último recurso
                "Sprites/Default"
            };

            Shader shader = null;
            foreach (string nome in shaders)
            {
                shader = Shader.Find(nome);
                if (shader != null) break;
            }
            if (shader == null)
            {
                Debug.LogError("VisualUtils: nenhum shader de partículas encontrado.");
                return null;
            }

            var mat = new Material(shader);

            // Textura (o URP chama-lhe _BaseMap, o Built-in _MainTex)
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", TexturaSuave);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", TexturaSuave);

            // Tornar o material transparente (propriedades comuns aos dois pipelines)
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);           // URP: transparente
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", aditivo ? 2f : 0f); // URP: 2 = aditivo
            if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", aditivo ? 4f : 2f);   // Built-in: 4 = aditivo
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(aditivo ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", 0f);  // partículas transparentes não escrevem profundidade
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }

        // ---------------------------------------------------------------
        // Sistema de partículas "estático"
        // ---------------------------------------------------------------
        /// <summary>
        /// Cria um GameObject filho com um ParticleSystem que não emite
        /// sozinho. As partículas são depois colocadas com Preencher().
        /// </summary>
        public static ParticleSystem CriarSistema(Transform pai, string nome, Material material, int maxParticulas)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(pai, false);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = maxParticulas;
            main.startSpeed = 0f;
            main.startLifetime = 1e6f;                                  // praticamente eternas
            main.simulationSpace = ParticleSystemSimulationSpace.Local; // rodam com o objeto pai
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;     // respeitam a escala do pai

            var emissao = ps.emission;
            emissao.enabled = false;   // não emite nada sozinho

            var forma = ps.shape;
            forma.enabled = false;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard; // viradas sempre para a câmara
            renderer.maxParticleSize = 5f; // permite partículas grandes quando a câmara se aproxima

            return ps;
        }

        /// <summary>Coloca no sistema as partículas já calculadas.</summary>
        public static void Preencher(ParticleSystem ps, ParticleSystem.Particle[] particulas)
        {
            ps.Play();
            ps.SetParticles(particulas, particulas.Length);
        }

        /// <summary>Cria uma partícula com posição, cor e tamanho.</summary>
        public static ParticleSystem.Particle Particula(Vector3 posicao, Color cor, float tamanho)
        {
            return new ParticleSystem.Particle
            {
                position = posicao,
                startColor = cor,
                startSize = tamanho,
                startLifetime = 1e6f,
                remainingLifetime = 1e6f
            };
        }

        // ---------------------------------------------------------------
        // Brilho (halo luminoso à volta de estrelas e corpos quentes)
        // ---------------------------------------------------------------
        /// <summary>
        /// Cria um halo: um sistema com UMA única partícula grande, suave e
        /// aditiva, sempre virada para a câmara.
        /// </summary>
        public static ParticleSystem CriarBrilho(Transform pai, string nome, Color cor, float tamanho)
        {
            var ps = CriarSistema(pai, nome, MaterialParticulas(true), 1);
            Preencher(ps, new[] { Particula(Vector3.zero, cor, tamanho) });
            return ps;
        }

        // ---------------------------------------------------------------
        // Esferas e materiais para corpos sólidos
        // ---------------------------------------------------------------
        /// <summary>Cria uma esfera (sem collider) com o raio e material dados.</summary>
        public static GameObject CriarEsfera(Transform pai, string nome, float raio, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = nome;
            Object.Destroy(go.GetComponent<Collider>());          // não precisamos de física
            go.transform.SetParent(pai, false);
            go.transform.localScale = Vector3.one * raio * 2f;    // a esfera primitiva tem raio 0.5
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>
        /// Material SEM iluminação (a cor é sempre a mesma, como se emitisse luz).
        /// Usado em estrelas e superfícies incandescentes.
        /// </summary>
        public static Material MaterialSemLuz(Texture2D textura, Color cor)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", textura);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", textura);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", cor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", cor);
            return mat;
        }

        /// <summary>
        /// Material COM iluminação (reage à luz da estrela: lado de dia e lado de noite).
        /// emissao: textura opcional das partes que brilham sozinhas (ex.: fendas de lava).
        /// transparente: para camadas como as nuvens de um planeta.
        /// </summary>
        public static Material MaterialComLuz(Texture2D textura, float suavidade = 0.05f,
            Texture2D emissao = null, float intensidadeEmissao = 1f, bool transparente = false)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            bool urp = shader != null;
            if (!urp) shader = Shader.Find("Standard");
            var mat = new Material(shader);

            // Textura base e "rugosidade" (smoothness baixa = superfície baça)
            mat.SetTexture(urp ? "_BaseMap" : "_MainTex", textura);
            mat.SetFloat(urp ? "_Smoothness" : "_Glossiness", suavidade);
            mat.SetFloat("_Metallic", 0f);

            // Emissão (zonas que brilham mesmo sem luz)
            if (emissao != null)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", emissao);
                mat.SetColor("_EmissionColor", Color.white * intensidadeEmissao);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            // Transparência (mistura alfa normal)
            if (transparente)
            {
                if (urp) { mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); }
                else { mat.SetFloat("_Mode", 2f); mat.EnableKeyword("_ALPHABLEND_ON"); }
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            return mat;
        }

        // ---------------------------------------------------------------
        // Malha de rocha irregular
        // ---------------------------------------------------------------
        private static Mesh esferaBase;

        /// <summary>
        /// Gera uma rocha a partir de uma esfera: cada vértice é empurrado
        /// para dentro/fora por uma soma de ondas em direções aleatórias.
        /// Como o deslocamento depende só da posição, vértices repetidos
        /// (nas costuras da esfera) mexem-se igual e não abrem buracos.
        /// facetada = true: cada triângulo tem vértices próprios, o que dá
        /// o aspeto "low-poly" de faces planas.
        /// </summary>
        public static Mesh MalhaRocha(float raio, float amplitude, Vector3 esticar, bool facetada = true)
        {
            if (esferaBase == null)
            {
                var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                esferaBase = temp.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(temp);
            }

            Vector3[] v = esferaBase.vertices;
            int[] t = esferaBase.triangles;
            Vector2[] uv = esferaBase.uv;

            // 6 "ondas" com direção, frequência e fase aleatórias
            const int ondas = 6;
            var dir = new Vector3[ondas];
            var freq = new float[ondas];
            var fase = new float[ondas];
            for (int i = 0; i < ondas; i++)
            {
                dir[i] = Random.onUnitSphere;
                freq[i] = Random.Range(1.5f, 4f);
                fase[i] = Random.Range(0f, 2f * Mathf.PI);
            }

            for (int k = 0; k < v.Length; k++)
            {
                Vector3 p = v[k].normalized;
                float d = 1f;
                for (int i = 0; i < ondas; i++)
                    d += amplitude * Mathf.Sin(Vector3.Dot(p, dir[i]) * freq[i] + fase[i]) / 3f;
                v[k] = Vector3.Scale(p * raio * d, esticar);
            }

            var malha = new Mesh();
            if (facetada)
            {
                var nv = new Vector3[t.Length];
                var nuv = new Vector2[t.Length];
                var nt = new int[t.Length];
                for (int k = 0; k < t.Length; k++) { nv[k] = v[t[k]]; nuv[k] = uv[t[k]]; nt[k] = k; }
                malha.vertices = nv; malha.uv = nuv; malha.triangles = nt;
            }
            else
            {
                malha.vertices = v; malha.uv = uv; malha.triangles = t;
            }
            malha.RecalculateNormals();
            malha.RecalculateBounds();
            return malha;
        }

        // ---------------------------------------------------------------
        // Pequenas utilidades matemáticas
        // ---------------------------------------------------------------
        /// <summary>
        /// Número aleatório com distribuição normal (média 0, desvio 1),
        /// pelo método de Box-Muller. Concentra valores perto do centro,
        /// o que dá às nuvens um núcleo mais denso.
        /// </summary>
        public static float Gauss()
        {
            float u = 1f - Random.value;  // evita log(0)
            float v = Random.value;
            return Mathf.Sqrt(-2f * Mathf.Log(u)) * Mathf.Cos(2f * Mathf.PI * v);
        }

        /// <summary>Converte "#rrggbb" numa Color, com a transparência indicada.</summary>
        public static Color Hex(string hex, float alfa = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            c.a = alfa;
            return c;
        }

        /// <summary>Destrói todos os filhos de um Transform (para reconstruir um elemento).</summary>
        public static void LimparFilhos(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Object.Destroy(t.GetChild(i).gameObject);
                else Object.DestroyImmediate(t.GetChild(i).gameObject);
            }
        }
    }
}
