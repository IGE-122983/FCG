using System.Collections.Generic;
using UnityEngine;
using SistemaPlanetario.Visuais;

namespace SistemaPlanetario.Fase2
{
    public class InterpretadorFase2 : MonoBehaviour
    {
        public struct EstadoTartaruga
        {
            public Vector3 posicao; // t
            public Vector3 h;       // frente (z)
            public Vector3 l;       // esquerda (-x)
            public Vector3 u;       // cima (y)

            public static EstadoTartaruga Inicial()
            {
                return new EstadoTartaruga
                {
                    posicao = Vector3.zero,
                    h = Vector3.forward, // z
                    l = Vector3.left,    // -x
                    u = Vector3.up       // y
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
            public EstadoTartaruga estadoTartaruga;
            public Transform referencialAnterior;
            public Transform ultimoCorpoOrbitalNoReferencialAnterior;
        }

        public class CorpoEstelarInfo : MonoBehaviour
        {
            public string simbolo;
            public float massa;
            public float raio;
            public float velocidadeRotacaoRadPorSeg; // alfa
            public float velocidadeOrbitaRadPorSeg;  // beta
            public float raioOrbita;
            public float faseInicialRad;
            public Vector3 eixoRotacaoLocal = Vector3.up;
        }

        public class PassoCena
        {
            public Transform raiz;
            public readonly List<GameObject> objetosCriados = new List<GameObject>();
            public readonly List<CorpoEstelarInfo> corposComMassa = new List<CorpoEstelarInfo>();
        }

        [Header("Fase inicial das órbitas")]
        [SerializeField] private bool faseInicialAleatoria = true;
        [SerializeField] private int sementeOrbita = 12345;

        public bool FaseInicialAleatoria
        {
            get => faseInicialAleatoria;
            set => faseInicialAleatoria = value;
        }

        public int SementeOrbita
        {
            get => sementeOrbita;
            set => sementeOrbita = value;
        }

        public void LimparCena()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
        }

        public PassoCena ConstruirPasso(
            IReadOnlyList<string> simbolos,
            ConfiguracaoFase2 config,
            int indicePasso,
            IReadOnlyList<ParametrosOrbitais> parametrosPorIndiceOrbital = null)
        {
            PassoCena passo = new PassoCena();
            passo.raiz = new GameObject($"Passo_F2_{indicePasso}").transform;
            passo.raiz.SetParent(transform, false);

            if (config == null || simbolos == null)
                return passo;

            Random.State estadoRngAnterior = Random.state;
            if (faseInicialAleatoria)
                Random.InitState(sementeOrbita + indicePasso * 7919);

            Transform referencialAtual = passo.raiz;
            Transform ultimoCorpoOrbitalNoReferencialAtual = null;
            EstadoTartaruga tartaruga = EstadoTartaruga.Inicial();
            Stack<EntradaPilha> pilha = new Stack<EntradaPilha>();

            int indiceElemento = 0;
            int indiceOrbital = 0;

            foreach (string s in simbolos)
            {
                if (string.IsNullOrWhiteSpace(s))
                    continue;

                switch (s)
                {
                    case "ff":
                        tartaruga.posicao += tartaruga.h * config.deslocamentoC;
                        break;

                    case "y+":
                        tartaruga.RodarEmEixo(tartaruga.u, config.anguloA);
                        break;

                    case "y-":
                        tartaruga.RodarEmEixo(tartaruga.u, -config.anguloA);
                        break;

                    case "x+":
                        tartaruga.RodarEmEixo(tartaruga.l, config.anguloA);
                        break;

                    case "x-":
                        tartaruga.RodarEmEixo(tartaruga.l, -config.anguloA);
                        break;

                    case "z+":
                        tartaruga.RodarEmEixo(tartaruga.h, config.anguloA);
                        break;

                    case "z-":
                        tartaruga.RodarEmEixo(tartaruga.h, -config.anguloA);
                        break;

                    case "[":
                    {
                        pilha.Push(new EntradaPilha
                        {
                            estadoTartaruga = tartaruga,
                            referencialAnterior = referencialAtual,
                            ultimoCorpoOrbitalNoReferencialAnterior = ultimoCorpoOrbitalNoReferencialAtual
                        });

                        GameObject goRef = new GameObject($"Ref_{indiceElemento++}");
                        Transform paiRef = ultimoCorpoOrbitalNoReferencialAtual != null
                            ? ultimoCorpoOrbitalNoReferencialAtual
                            : referencialAtual;

                        goRef.transform.SetParent(paiRef, false);
                        goRef.transform.localPosition = tartaruga.posicao;

                        Vector3 zAxis = tartaruga.h.normalized;
                        Vector3 yAxis = tartaruga.u.normalized;
                        goRef.transform.localRotation = Quaternion.LookRotation(zAxis, yAxis);

                        referencialAtual = goRef.transform;
                        ultimoCorpoOrbitalNoReferencialAtual = null;
                        tartaruga = EstadoTartaruga.Inicial();
                        passo.objetosCriados.Add(goRef);
                        break;
                    }

                    case "]":
                    {
                        if (pilha.Count > 0)
                        {
                            EntradaPilha entrada = pilha.Pop();
                            tartaruga = entrada.estadoTartaruga;
                            referencialAtual = entrada.referencialAnterior;
                            ultimoCorpoOrbitalNoReferencialAtual = entrada.ultimoCorpoOrbitalNoReferencialAnterior;
                        }
                        break;
                    }

                    case "Nv":
                    {
                        GameObject go = new GameObject($"Nv_{indiceElemento++}");
                        go.transform.SetParent(referencialAtual, false);
                        go.transform.localPosition = tartaruga.posicao;

                        float raioNuvem = Mathf.Max(1f, config.larguraGasDg * 4f);
                        go.AddComponent<Nuvem>().Configurar(raioNuvem);
                        go.AddComponent<Transicionavel>().Registar();
                        passo.objetosCriados.Add(go);
                        break;
                    }

                    case "Eb":
                    {
                        GameObject go = new GameObject($"Eb_{indiceElemento++}");
                        go.transform.SetParent(referencialAtual, false);
                        go.transform.localPosition = tartaruga.posicao;

                        go.AddComponent<ProtoEstrela>().Configurar(config.raioEstrela);
                        go.AddComponent<Transicionavel>().Registar();

                        var info = go.AddComponent<CorpoEstelarInfo>();
                        info.simbolo = s;
                        info.massa = config.massaEstrela;
                        info.raio = config.raioEstrela;
                        info.eixoRotacaoLocal = tartaruga.u.normalized;

                        passo.objetosCriados.Add(go);
                        passo.corposComMassa.Add(info);
                        break;
                    }

                    case "Ea":
                    {
                        GameObject go = new GameObject($"Ea_{indiceElemento++}");
                        go.transform.SetParent(referencialAtual, false);
                        go.transform.localPosition = tartaruga.posicao;

                        go.AddComponent<Estrela>().Configurar(config.raioEstrela);
                        go.AddComponent<Transicionavel>().Registar();

                        var info = go.AddComponent<CorpoEstelarInfo>();
                        info.simbolo = s;
                        info.massa = config.massaEstrela;
                        info.raio = config.raioEstrela;
                        info.eixoRotacaoLocal = tartaruga.u.normalized;

                        passo.objetosCriados.Add(go);
                        passo.corposComMassa.Add(info);
                        break;
                    }

                    case "G1":
                    case "R1":
                    {
                        bool ehGas = s == "G1";
                        float largura = ehGas ? config.larguraGasDg : config.larguraRochasDr;
                        float raioInterior = tartaruga.posicao.magnitude;
                        float raioExterior = raioInterior + largura;

                        GameObject go = new GameObject($"{s}_{indiceElemento++}");
                        go.transform.SetParent(referencialAtual, false);
                        go.transform.localPosition = Vector3.zero;

                        Vector3 dirL = tartaruga.l.normalized;
                        if (dirL.sqrMagnitude > 0.0001f)
                            go.transform.localRotation = Quaternion.FromToRotation(Vector3.right, dirL);

                        if (ehGas)
                            go.AddComponent<Disco>().Configurar(raioInterior, raioExterior);
                        else
                            go.AddComponent<Anel>().Configurar(Mathf.Max(0.01f, (raioInterior + raioExterior) * 0.5f));

                        go.AddComponent<Transicionavel>().Registar();
                        passo.objetosCriados.Add(go);
                        break;
                    }

                    case "Pc":
                    case "Pb":
                    case "Pa":
                    case "La":
                    {
                        bool ehLua = s == "La";
                        float raioCorpo = ehLua ? config.raioLua : config.raioPlaneta;
                        float massaCorpo = ehLua ? config.massaLua : config.massaPlaneta;
                        float raioOrbita = tartaruga.posicao.magnitude;
                        float faseInicial = faseInicialAleatoria
                            ? Random.Range(0f, Mathf.PI * 2f)
                            : 0f;

                        ParametrosOrbitais paramsOrb = default;
                        if (parametrosPorIndiceOrbital != null && indiceOrbital < parametrosPorIndiceOrbital.Count)
                            paramsOrb = parametrosPorIndiceOrbital[indiceOrbital];
                        indiceOrbital++;

                        GameObject go = new GameObject($"{s}_{indiceElemento++}");
                        go.transform.SetParent(referencialAtual, false);

                        if (s == "Pc") go.AddComponent<Planetesimal>().Configurar(raioCorpo);
                        else if (s == "Pb") go.AddComponent<ProtoPlaneta>().Configurar(raioCorpo);
                        else if (s == "Pa") go.AddComponent<SistemaPlanetario.Visuais.Planeta>().Configurar(raioCorpo);
                        else go.AddComponent<Lua>().Configurar(raioCorpo, Mathf.Max(0.1f, raioOrbita), indiceElemento);

                        go.AddComponent<Transicionavel>().Registar();

                        var info = go.AddComponent<CorpoEstelarInfo>();
                        info.simbolo = s;
                        info.massa = massaCorpo;
                        info.raio = raioCorpo;
                        info.raioOrbita = raioOrbita;
                        info.faseInicialRad = faseInicial;
                        info.velocidadeRotacaoRadPorSeg = paramsOrb.velocidadeRotacao;
                        info.velocidadeOrbitaRadPorSeg = paramsOrb.velocidadeOrbita;
                        info.eixoRotacaoLocal = tartaruga.u.normalized;

                        go.transform.localPosition = new Vector3(
                            Mathf.Cos(faseInicial) * raioOrbita,
                            0f,
                            Mathf.Sin(faseInicial) * raioOrbita
                        );

                        passo.objetosCriados.Add(go);
                        passo.corposComMassa.Add(info);

                        if (!ehLua)
                            ultimoCorpoOrbitalNoReferencialAtual = go.transform;

                        break;
                    }
                }
            }

            Random.state = estadoRngAnterior;
            return passo;
        }
    }
}