using System.Collections.Generic;
using UnityEngine;
using SistemaPlanetario.Visuais;

public class Interpretador : MonoBehaviour
{
    public class Elemento
    {
        public string token;     // símbolo completo, tal como está na palavra
        public string simbolo;   // símbolo principal: n, p, e, d3, d2, d1, D, M, N, P
        public GameObject go;
    }

    public class Passo
    {
        public Transform raiz;
        public List<Elemento> elementos = new List<Elemento>();
    }

    public void LimparPassos()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }

    public Passo ConstruirPasso(string word, int passoIndex, float radius)
    {
        Passo passo = new Passo();
        passo.raiz = new GameObject("Passo " + passoIndex).transform;
        passo.raiz.SetParent(transform, false);

        int indiceOrbita = 0;
        Transform ultimoCorpo = null;

        Stack<Transform> pilha = new Stack<Transform>();

        Dictionary<Transform, int> luasPorCorpo =
            new Dictionary<Transform, int>();

        // Cada símbolo da palavra está separado por espaços (ex.: "e P[l][l] N M").
        // Dentro de um símbolo podem existir ramos [ ] com luas.
        string[] tokens = word.Split(
            new char[] { ' ' },
            System.StringSplitOptions.RemoveEmptyEntries
        );

        foreach (string token in tokens)
        {
            // Separar o token em símbolos, incluindo [ e ] (d3, d2 e d1 contam como um só)
            List<string> simbolos = new List<string>();

            for (int i = 0; i < token.Length; i++)
            {
                char c = token[i];

                if (c == 'd' && i + 1 < token.Length && char.IsDigit(token[i + 1]))
                {
                    simbolos.Add(token.Substring(i, 2));
                    i++;
                }
                else
                {
                    simbolos.Add(c.ToString());
                }
            }

            Elemento elemento = null;

            // Interpretar os símbolos
            foreach (string s in simbolos)
            {
                if (s == "[")
                {
                    if (ultimoCorpo != null)
                        pilha.Push(ultimoCorpo);
                    continue;
                }

                if (s == "]")
                {
                    if (pilha.Count > 0)
                        ultimoCorpo = pilha.Pop();
                    continue;
                }

                // Semente fixa por símbolo e órbita: o mesmo elemento sai sempre
                // igual (a mesma nuvem, o mesmo planeta), em vez de ser sorteado
                // de novo a cada passo.
                int numeroDaLua = 0;
                if (s == "l" && pilha.Count > 0 && luasPorCorpo.ContainsKey(pilha.Peek()))
                    numeroDaLua = luasPorCorpo[pilha.Peek()];
                Random.InitState(Semente(s, indiceOrbita, numeroDaLua));

                GameObject go = new GameObject(s);
                go.transform.SetParent(passo.raiz, false);
                bool principal = true;   // false para as luas (pertencem ao corpo do token)

                switch (s)
                {
                    case "n":
                        go.AddComponent<Nuvem>().Configurar(3.5f * radius);
                        break;

                    case "p":
                        go.AddComponent<ProtoEstrela>().Configurar(0.7f);
                        ultimoCorpo = go.transform;
                        break;

                    case "e":
                        go.AddComponent<Estrela>().Configurar(1.1f);
                        ultimoCorpo = go.transform;
                        break;

                    case "d3":
                    case "d2":
                    case "d1":
                        int k = s[1] - '0';

                        go.AddComponent<Disco>().Configurar(
                            radius * (indiceOrbita + 0.5f),
                            (k + 0.5f) * radius
                        );
                        break;

                    case "D":
                        indiceOrbita++;

                        go.AddComponent<Anel>().Configurar(
                            radius * indiceOrbita
                        );
                        break;

                    case "M":
                    case "N":
                    case "P":
                        indiceOrbita++;

                        if (s == "M") go.AddComponent<Planetesimal>().Configurar(0.25f);
                        if (s == "N") go.AddComponent<ProtoPlaneta>().Configurar(0.45f);
                        if (s == "P") go.AddComponent<SistemaPlanetario.Visuais.Planeta>().Configurar(0.7f);

                        // Os corpos ficam no contentor do passo (centro = posição da
                        // estrela) e não dentro da estrela: a estrela tem escala 0.55,
                        // o que encolhia as órbitas e os corpos e os tirava de cima
                        // dos anéis onde se formaram.
                        Orbita orbita = go.AddComponent<Orbita>();
                        orbita.raio = radius * indiceOrbita;
                        orbita.velocidade = 40f / Mathf.Pow(indiceOrbita, 1.5f);
                        orbita.faseInicial = indiceOrbita * 97f;

                        ultimoCorpo = go.transform;
                        break;

                    case "l":
                        principal = false;

                        if (pilha.Count > 0)
                        {
                            Transform pai = pilha.Peek();

                            go.transform.SetParent(pai, false);

                            if (!luasPorCorpo.ContainsKey(pai))
                                luasPorCorpo[pai] = 0;

                            int numeroLua = luasPorCorpo[pai];

                            go.AddComponent<Lua>().Configurar(
                                0.13f,
                                1.25f,
                                numeroLua
                            );

                            luasPorCorpo[pai]++;
                        }
                        else
                        {
                            Debug.LogWarning("Lua sem planeta associado!");
                            Destroy(go);
                        }
                        break;

                    default:
                        principal = false;
                        Destroy(go);
                        break;
                }

                // O primeiro objeto do token é o que representa o símbolo nas transições
                if (principal && elemento == null)
                {
                    go.AddComponent<Transicionavel>().Registar();
                    elemento = new Elemento { token = token, simbolo = s, go = go };
                }
            }

            // Guardar sempre um elemento por token, para a ordem bater certo com a palavra
            passo.elementos.Add(elemento ?? new Elemento { token = token, simbolo = token, go = null });
        }

        return passo;
    }

    // Semente determinística a partir do símbolo e da posição na palavra
    private static int Semente(string simbolo, int orbita, int lua)
    {
        int h = 17;
        foreach (char c in simbolo) h = h * 31 + c;
        h = h * 31 + orbita;
        h = h * 31 + lua;
        return h;
    }
}