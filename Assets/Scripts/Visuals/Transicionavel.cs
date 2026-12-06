using System.Collections.Generic;
using UnityEngine;

namespace SistemaPlanetario.Visuais
{
    // Componente anexado pelo Interpretador aos elementos principais da Fase 1 para que
    // Transicoes possa animar escala, transparência de partículas e intensidade de luzes.
    public class Transicionavel : MonoBehaviour
    {
        private Vector3 escalaBase;
        private readonly List<Material> materiaisParticulas = new List<Material>();
        private readonly List<Light> luzes = new List<Light>();
        private readonly List<float> intensidadesBase = new List<float>();
        private readonly List<Renderer> renderers = new List<Renderer>();
        private float alfa = 1f, brilho = 1f;

        /// <summary>Chamar logo depois de Configurar(): regista o estado normal do elemento.</summary>
        public void Registar()
        {
            escalaBase = transform.localScale;
            materiaisParticulas.Clear(); luzes.Clear(); intensidadesBase.Clear(); renderers.Clear();

            foreach (var r in GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                if (EDeUmaLua(r.transform)) continue;
                if (r.sharedMaterial != null) materiaisParticulas.Add(r.sharedMaterial);
                renderers.Add(r);
            }
            foreach (var l in GetComponentsInChildren<Light>(true))
            {
                if (EDeUmaLua(l.transform)) continue;
                luzes.Add(l);
                intensidadesBase.Add(l.intensity);
            }
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
                if (!EDeUmaLua(r.transform)) renderers.Add(r);
        }

        /// <summary>Transparência das partículas e das luzes (0 a 1).</summary>
        public void Alfa(float a)
        {
            alfa = Mathf.Clamp01(a);
            foreach (var m in materiaisParticulas)
            {
                Color c = new Color(1f, 1f, 1f, alfa);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); // URP
                if (m.HasProperty("_Color")) m.SetColor("_Color", c);         // Built-in
                if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c); // Legacy
            }
            AtualizarLuzes();
        }

        /// <summary>Multiplica a intensidade das luzes (1 = normal).</summary>
        public void Brilho(float b)
        {
            brilho = b;
            AtualizarLuzes();
        }

        /// <summary>Escala uniforme em relação ao tamanho normal (0 = desaparece).</summary>
        public void Escala(float s)
        {
            Escala(new Vector3(s, s, s));
        }

        /// <summary>Escala em cada eixo em relação ao tamanho normal.</summary>
        public void Escala(Vector3 s)
        {
            transform.localScale = Vector3.Scale(escalaBase, s);
            // Uma escala quase nula desativa os renderers para evitar pontos residuais
            bool visivel = s.x > 0.001f && s.y > 0.001f && s.z > 0.001f;
            foreach (var r in renderers) if (r != null) r.enabled = visivel;
        }

        /// <summary>Volta ao estado normal (fim da transição).</summary>
        public void Repor()
        {
            Alfa(1f);
            Brilho(1f);
            Escala(1f);
        }

        // Ignora sub-hierarquias com o componente Lua ao registar os renderers/luzes de um corpo pai
        private bool EDeUmaLua(Transform t)
        {
            return t != transform && t.GetComponentInParent<Lua>() != null && GetComponent<Lua>() == null;
        }

        private void AtualizarLuzes()
        {
            for (int i = 0; i < luzes.Count; i++)
                if (luzes[i] != null) luzes[i].intensity = intensidadesBase[i] * alfa * brilho;
        }
    }
}
