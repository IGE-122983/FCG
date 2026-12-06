using System;
using System.Collections.Generic;
using UnityEngine;

namespace SistemaPlanetario.Fase2
{
    // Símbolo da palavra na Fase 2; os corpos orbitais (Pc, Pb, Pa, La) transportam
    // as velocidades de rotação (alfa) e de órbita (beta) vindas da produção que os gerou.
    [Serializable]
    public class SimboloF2
    {
        public string id;
        public float alfa;     // Rotação própria (rad/s)
        public float beta;     // Órbita (rad/s)
        public int linhagem;   // Identifica o mesmo corpo ao longo das transições Pc -> Pb -> Pa

        public SimboloF2(string id, float alfa, float beta, int linhagem)
        {
            this.id = id;
            this.alfa = alfa;
            this.beta = beta;
            this.linhagem = linhagem;
        }

        public override string ToString() => id;
    }

    // Motor do L-System estocástico e paramétrico da Fase 2, com histórico determinístico por semente.
    public class LSystemEstocastico
    {
        private struct EstadoPasso
        {
            public List<SimboloF2> simbolos;
            public UnityEngine.Random.State estadoRngAntesDoPasso; // Guardado para recuar e voltar a gerar a mesma palavra
            public int proximaLinhagem;
        }

        private ConfiguracaoFase2 config;
        private int sementeDerivacao;
        private readonly List<EstadoPasso> historico = new List<EstadoPasso>();
        private int passoAtual = 0;

        public ConfiguracaoFase2 Config => config;
        public int PassoAtual => passoAtual;
        public int SementeDerivacao => sementeDerivacao;
        public IReadOnlyList<SimboloF2> SimbolosAtuais => historico.Count > 0 ? historico[passoAtual].simbolos : (IReadOnlyList<SimboloF2>)Array.Empty<SimboloF2>();
        public string PalavraAtual => historico.Count > 0 ? string.Join(" ", historico[passoAtual].simbolos) : string.Empty;
        public bool Terminou { get; private set; }

        public bool Inicializar(TextAsset ficheiro, int semente, out string erro)
        {
            if (ficheiro == null)
            {
                erro = "Ficheiro de configuração não atribuído.";
                return false;
            }
            return InicializarComTexto(ficheiro.text, semente, out erro);
        }

        public bool InicializarComTexto(string conteudoConfig, int semente, out string erro)
        {
            erro = null;
            historico.Clear();
            passoAtual = 0;
            Terminou = false;

            if (!ConfiguracaoFase2.CarregarTexto(conteudoConfig, out config, out erro))
                return false;

            ReiniciarComSemente(semente);
            return true;
        }

        public void ReiniciarComSemente(int novaSemente)
        {
            if (config == null) return;

            sementeDerivacao = novaSemente;
            historico.Clear();
            passoAtual = 0;

            // Isola o gerador da derivação para não afetar o gerador global do Unity
            UnityEngine.Random.State backup = UnityEngine.Random.state;
            UnityEngine.Random.InitState(sementeDerivacao);
            UnityEngine.Random.State estadoInicial = UnityEngine.Random.state;
            UnityEngine.Random.state = backup;

            int linhagem = 0;
            var iniciais = new List<SimboloF2>();
            foreach (string id in TokenizarPalavra(config.axioma))
                iniciais.Add(new SimboloF2(id, 0f, 0f, linhagem++));

            historico.Add(new EstadoPasso
            {
                simbolos = iniciais,
                estadoRngAntesDoPasso = estadoInicial,
                proximaLinhagem = linhagem
            });

            Terminou = !ExisteAlgumaProducaoAplicavel(iniciais);
        }

        public bool AvancarPasso()
        {
            if (config == null || historico.Count == 0)
                return false;

            // Já derivado antes (depois de recuar): mostra a mesma palavra
            if (passoAtual + 1 < historico.Count)
            {
                passoAtual++;
                Terminou = !ExisteAlgumaProducaoAplicavel(historico[passoAtual].simbolos);
                return true;
            }

            if (Terminou)
                return false;

            EstadoPasso atual = historico[passoAtual];
            UnityEngine.Random.State backup = UnityEngine.Random.state;
            UnityEngine.Random.state = atual.estadoRngAntesDoPasso;

            int proxima = atual.proximaLinhagem;
            List<SimboloF2> proximaPalavra = DerivarListaSimbolos(atual.simbolos, ref proxima);
            UnityEngine.Random.State depois = UnityEngine.Random.state;

            UnityEngine.Random.state = backup;

            historico.Add(new EstadoPasso
            {
                simbolos = proximaPalavra,
                estadoRngAntesDoPasso = depois,
                proximaLinhagem = proxima
            });

            passoAtual++;
            Terminou = !ExisteAlgumaProducaoAplicavel(proximaPalavra);
            return true;
        }

        public bool RecuarPasso()
        {
            if (passoAtual <= 0)
                return false;

            passoAtual--;
            Terminou = !ExisteAlgumaProducaoAplicavel(historico[passoAtual].simbolos);
            return true;
        }

        public List<ProducaoEstocastica> ObterProducoesPara(string simbolo)
        {
            var candidatas = new List<ProducaoEstocastica>();
            if (config == null) return candidatas;

            foreach (var p in config.producoes)
                if (p.predecessor == simbolo)
                    candidatas.Add(p);

            return candidatas;
        }

        // No ficheiro, todos os símbolos (incluindo [_ e _]) estão separados por espaços
        public static List<string> TokenizarPalavra(string palavra)
        {
            var tokens = new List<string>();
            if (string.IsNullOrWhiteSpace(palavra))
                return tokens;

            tokens.AddRange(palavra.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
            return tokens;
        }

        // Fim da evolução: nenhum símbolo da palavra tem produção no ficheiro
        private bool ExisteAlgumaProducaoAplicavel(List<SimboloF2> simbolos)
        {
            if (config == null || simbolos == null) return false;

            foreach (SimboloF2 s in simbolos)
                foreach (var p in config.producoes)
                    if (p.predecessor == s.id)
                        return true;

            return false;
        }

        private List<SimboloF2> DerivarListaSimbolos(List<SimboloF2> entrada, ref int proximaLinhagem)
        {
            var saida = new List<SimboloF2>();

            foreach (SimboloF2 simbolo in entrada)
            {
                List<ProducaoEstocastica> candidatas = ObterProducoesPara(simbolo.id);
                if (candidatas.Count == 0)
                {
                    saida.Add(simbolo); // Produção identidade
                    continue;
                }

                ProducaoEstocastica escolhida = SortearPorPeso(candidatas);

                int orbitaisNoCorpo = 0;
                foreach (string id in escolhida.sucessor)
                    if (ConfiguracaoFase2.EhSimboloOrbital(id))
                        orbitaisNoCorpo++;

                // Pc -> Pb -> Pa: o corpo novo é o mesmo corpo, herda a linhagem (e com ela a fase)
                bool herda = ConfiguracaoFase2.EhSimboloOrbital(simbolo.id) && orbitaisNoCorpo == 1;

                int k = 0;
                foreach (string id in escolhida.sucessor)
                {
                    if (ConfiguracaoFase2.EhSimboloOrbital(id))
                    {
                        ParametrosOrbitais o = k < escolhida.orbitasSucessor.Count ? escolhida.orbitasSucessor[k] : default;
                        k++;
                        int linhagem = herda ? simbolo.linhagem : proximaLinhagem++;
                        saida.Add(new SimboloF2(id, o.velocidadeRotacao, o.velocidadeOrbita, linhagem));
                    }
                    else
                    {
                        saida.Add(new SimboloF2(id, 0f, 0f, proximaLinhagem++));
                    }
                }
            }

            return saida;
        }

        // Escolhe uma produção com probabilidade proporcional ao peso
        private static ProducaoEstocastica SortearPorPeso(List<ProducaoEstocastica> candidatas)
        {
            int soma = 0;
            foreach (var c in candidatas)
                soma += Math.Max(0, c.peso);

            if (soma <= 0)
                return candidatas[0];

            int sorteio = UnityEngine.Random.Range(0, soma);
            int acumulado = 0;

            foreach (var c in candidatas)
            {
                acumulado += Math.Max(0, c.peso);
                if (sorteio < acumulado)
                    return c;
            }

            return candidatas[candidatas.Count - 1];
        }
    }
}
