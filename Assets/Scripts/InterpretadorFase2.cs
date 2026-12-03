using System.Collections.Generic;
using UnityEngine;
using SistemaPlanetario.Visuais;

namespace SistemaPlanetario.Fase2
{
    public class InterpretadorFase2 : MonoBehaviour
    {
        // Estado da tartaruga: posição t e orientação h (frente), l (esquerda), u (cima).
        // Sempre local ao sistema de referência atual.
        public struct EstadoTartaruga
        {
            public Vector3 posicao; // t
            public Vector3 h;       // frente
            public Vector3 l;       // esquerda
            public Vector3 u;       // cima

            // Início: h, l, u segundo z, -x, y
            public static EstadoTartaruga Inicial()
            {
                return new EstadoTartaruga
                {
                    posicao = Vector3.zero,
                    h = Vector3.forward,
                    l = Vector3.left,
                    u = Vector3.up
                };
            }

            public void RodarEmEixo(Vector3 eixo, float anguloRad)
            {
                Quaternion q = Quaternion.AngleAxis(anguloRad * Mathf.Rad2Deg, eixo.normalized);
                h = (q * h).normalized;
                l = (q * l).normalized;
                u = (q * u).normalized;
            }
        }

        private struct EntradaPilha
        {
            public EstadoTartaruga tartaruga;
            public Transform referencial;
            public CorpoEstelarInfo ultimoOrbital;
        }

        // Dados físicos e de animação de cada objeto estelar com massa
        public class CorpoEstelarInfo : MonoBehaviour
        {
            public string simbolo;
            public float massa;
            public float raio;
            public float velocidadeRotacaoRadPorSeg;  // alfa
            public float velocidadeOrbitaRadPorSeg;   // beta
            public int linhagem;                      // mantém a fase entre Pc -> Pb -> Pa
            public Vector3 eixoRotacaoLocal = Vector3.up; // u da tartaruga, no referencial onde está
            public Quaternion orientacaoInicialLocal = Quaternion.identity; // orientação base (h, -l, u) para alinhar os polos com u
            public Transform pivotOrbita;             // roda em torno do eixo y do referencial (null = sem órbita)
        }

        public class PassoCena
        {
            public Transform raiz;
            public readonly List<GameObject> objetosCriados = new List<GameObject>();
            public readonly List<CorpoEstelarInfo> corposComMassa = new List<CorpoEstelarInfo>();
        }

        public void LimparCena()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
        }

        public PassoCena ConstruirPasso(IReadOnlyList<SimboloF2> simbolos, ConfiguracaoFase2 config, int indicePasso)
        {
            PassoCena passo = new PassoCena();
            passo.raiz = new GameObject($"Passo_F2_{indicePasso}").transform;
            passo.raiz.SetParent(transform, false);

            if (config == null || simbolos == null)
                return passo;

            Transform referencial = passo.raiz;            // sistema de referência global
            CorpoEstelarInfo ultimoOrbital = null;         // último objeto com órbita neste referencial
            EstadoTartaruga t = EstadoTartaruga.Inicial();
            Stack<EntradaPilha> pilha = new Stack<EntradaPilha>();
            int n = 0;

            foreach (SimboloF2 s in simbolos)
            {
                switch (s.id)
                {
                    // ---------- Estado da tartaruga ----------
                    case "ff":
                        t.posicao += t.h * config.deslocamentoC;
                        // Ao avançar após um objeto orbital, o próximo [_ já não pertence ao corpo anterior
                        ultimoOrbital = null;
                        break;
                    case "y+": t.RodarEmEixo(t.u, config.anguloA); break;   // vira à direita
                    case "y-": t.RodarEmEixo(t.u, -config.anguloA); break;  // vira à esquerda
                    case "x+": t.RodarEmEixo(t.l, -config.anguloA); break;  // inclina para baixo
                    case "x-": t.RodarEmEixo(t.l, config.anguloA); break;   // inclina para cima
                    case "z+": t.RodarEmEixo(t.h, config.anguloA); break;   // rola para a esquerda
                    case "z-": t.RodarEmEixo(t.h, -config.anguloA); break;  // rola para a direita

                    // ---------- Hierarquia de referenciais ----------
                    case "[_":
                    case "[":
                    {
                        pilha.Push(new EntradaPilha { tartaruga = t, referencial = referencial, ultimoOrbital = ultimoOrbital });

                        // O novo referencial acompanha a órbita do objeto que o precede (filho do pivot
                        // da órbita, não do corpo, para não rodar com a rotação própria do corpo).
                        // Se esse objeto não existir, fica fixo em relação ao referencial atual.
                        Transform pai = ultimoOrbital != null ? ultimoOrbital.pivotOrbita : referencial;

                        GameObject goRef = new GameObject($"Referencial_{n++}");
                        goRef.transform.SetParent(pai, false);
                        goRef.transform.localPosition = t.posicao;
                        // eixos z, x, y do novo referencial = h, -l, u da tartaruga
                        goRef.transform.localRotation = Quaternion.LookRotation(t.h, t.u);
                        passo.objetosCriados.Add(goRef);

                        referencial = goRef.transform;
                        ultimoOrbital = null;
                        t = EstadoTartaruga.Inicial();
                        break;
                    }

                    case "_]":
                    case "]":
                    {
                        if (pilha.Count > 0)
                        {
                            EntradaPilha e = pilha.Pop();
                            t = e.tartaruga;
                            referencial = e.referencial;
                            ultimoOrbital = e.ultimoOrbital;
                        }
                        break;
                    }

                    // ---------- Objetos estelares ----------
                    case "Nv":
                    {
                        GameObject go = CriarObjeto($"Nv_{n++}", referencial, t.posicao, passo);
                        go.AddComponent<Nuvem>().Configurar(Mathf.Max(4f, config.deslocamentoC * 10f));
                        // Nuvem não tem órbita; limpa a referência para o [_ seguinte ficar fixo em F_a
                        ultimoOrbital = null;
                        break;
                    }

                    case "Eb":
                    case "Ea":
                    {
                        GameObject go = CriarObjeto($"{s.id}_{n++}", referencial, t.posicao, passo);
                        go.transform.localRotation = Quaternion.LookRotation(t.h, t.u);
                        if (s.id == "Eb") go.AddComponent<ProtoEstrela>().Configurar(config.raioEstrela);
                        else go.AddComponent<Estrela>().Configurar(config.raioEstrela);

                        var info = go.AddComponent<CorpoEstelarInfo>();
                        info.simbolo = s.id;
                        info.massa = config.massaEstrela;
                        info.raio = config.raioEstrela;
                        info.linhagem = s.linhagem;
                        passo.corposComMassa.Add(info);

                        // Estrelas em F_a não orbitam; o [_ seguinte fica fixo em relação à estrela
                        ultimoOrbital = null;
                        break;
                    }

                    case "G1":
                    case "R1":
                    {
                        // Anel centrado na origem do referencial, no plano dos vetores h e l,
                        // raio interior ||t|| e raio exterior ||t|| + d
                        bool gas = s.id == "G1";
                        float raioInterior = t.posicao.magnitude;
                        float largura = gas ? config.larguraGasDg : config.larguraRochasDr;

                        GameObject go = CriarObjeto($"{s.id}_{n++}", referencial, Vector3.zero, passo);
                        go.transform.localRotation = Quaternion.LookRotation(t.h, t.u);

                        if (gas)
                        {
                            go.AddComponent<Disco>().Configurar(raioInterior, raioInterior + largura);
                        }
                        else
                        {
                            var anel = go.AddComponent<Anel>();
                            // Anel.cs original usa distribuição Gaussiana (±3σ ≈ 99.7% dentro do intervalo [||t||, ||t|| + dr])
                            anel.largura = largura / 6f;
                            anel.tamanhoRocha = Mathf.Clamp(largura * 0.15f, 0.002f, 0.12f);
                            anel.espessura = Mathf.Min(anel.espessura, largura * 0.15f);
                            anel.Configurar(Mathf.Max(0.01f, raioInterior + largura * 0.5f));
                        }

                        // Anéis não têm órbita; o [_ seguinte fica fixo em relação a F_a
                        ultimoOrbital = null;
                        break;
                    }

                    case "Pc":
                    case "Pb":
                    case "Pa":
                    case "La":
                    {
                        bool lua = s.id == "La";
                        float raio = lua ? config.raioLua : config.raioPlaneta;

                        // Pivot na origem do referencial: a órbita é a rotação do pivot em torno do eixo y.
                        // Raio da órbita = ||t|| porque o corpo fica na posição da tartaruga.
                        GameObject pivot = new GameObject($"Orbita_{s.id}_{n}");
                        pivot.transform.SetParent(referencial, false);
                        passo.objetosCriados.Add(pivot);

                        GameObject corpo = new GameObject($"{s.id}_{n++}");
                        corpo.transform.SetParent(pivot.transform, false);
                        corpo.transform.localPosition = t.posicao;
                        // Alinha os eixos locais (z, x, y) com (h, -l, u) para os polos coincidirem com u
                        Quaternion orientacaoInicial = Quaternion.LookRotation(t.h, t.u);
                        corpo.transform.localRotation = orientacaoInicial;
                        passo.objetosCriados.Add(corpo);

                        // O visual fica num filho, para a rotação própria não mexer na posição.
                        // Configurar(...) constrói os filhos visuais sincronamente e enabled = false
                        // impede o Update() hardcoded da Fase 1 de rodar a esfera, deixando apenas
                        // AnimadorOrbitalFase2 controlar α em torno de u (sem alterar Assets/Scripts/Visuals/).
                        GameObject visual = new GameObject("Visual");
                        visual.transform.SetParent(corpo.transform, false);

                        if (s.id == "Pc")
                        {
                            var vis = visual.AddComponent<Planetesimal>();
                            vis.Configurar(raio);
                            vis.enabled = false;
                        }
                        else if (s.id == "Pb")
                        {
                            var vis = visual.AddComponent<ProtoPlaneta>();
                            vis.Configurar(raio);
                            vis.enabled = false;
                        }
                        else if (s.id == "Pa")
                        {
                            var vis = visual.AddComponent<SistemaPlanetario.Visuais.Planeta>();
                            vis.Configurar(raio);
                            vis.enabled = false;
                        }
                        else
                        {
                            var vis = visual.AddComponent<Lua>();
                            vis.Configurar(raio, 0f, 0);
                            vis.enabled = false;
                            // A Lua da fase 1 traz a sua própria órbita; aqui quem anima é o AnimadorOrbitalFase2
                            var orbitaAntiga = visual.GetComponent<Orbita>();
                            if (orbitaAntiga != null) DestroyImmediate(orbitaAntiga);
                            visual.transform.localPosition = Vector3.zero;
                        }

                        var info = corpo.AddComponent<CorpoEstelarInfo>();
                        info.simbolo = s.id;
                        info.massa = lua ? config.massaLua : config.massaPlaneta;
                        info.raio = raio;
                        info.velocidadeRotacaoRadPorSeg = s.alfa;
                        info.velocidadeOrbitaRadPorSeg = s.beta;
                        info.linhagem = s.linhagem;
                        info.eixoRotacaoLocal = t.u.normalized;
                        info.orientacaoInicialLocal = orientacaoInicial;
                        info.pivotOrbita = pivot.transform;

                        passo.corposComMassa.Add(info);
                        ultimoOrbital = info;
                        break;
                    }
                }
            }

            return passo;
        }

        private static GameObject CriarObjeto(string nome, Transform pai, Vector3 posicao, PassoCena passo)
        {
            GameObject go = new GameObject(nome);
            go.transform.SetParent(pai, false);
            go.transform.localPosition = posicao;
            passo.objetosCriados.Add(go);
            return go;
        }
    }
}
