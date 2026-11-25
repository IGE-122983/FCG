using System;
using System.Collections.Generic;
using UnityEngine;

namespace SistemaPlanetario.Fase2
{ 
    public class LSystemEstocastico
    {
        private struct EstadoPasso
        {
            public List<string> simbolos;
            public UnityEngine.Random.State estadoRngAntesDoPasso;
        }

        private ConfiguracaoFase2 config;
        private int sementeDerivacao;
        private readonly List<EstadoPasso> historico = new List<EstadoPasso>();
        private int passoAtual = 0;

        public ConfiguracaoFase2 Config => config;
        public int PassoAtual => passoAtual;
        public int TotalPassosDerivados => Math.Max(0, historico.Count - 1);
        public IReadOnlyList<string> SimbolosAtuais => historico.Count > 0 ? historico[passoAtual].simbolos : Array.Empty<string>();
        public string PalavraAtual => historico.Count > 0 ? string.Join(" ", historico[passoAtual].simbolos) : string.Empty;
        public bool Terminou { get; private set; }

        public bool Inicializar(TextAsset ficheiro, int semente, out string erro)
        {
            erro = null;
            historico.Clear();
            passoAtual = 0;
            Terminou = false;

            if (!ConfiguracaoFase2.TentarCarregar(ficheiro, out config, out erro))
                return false;

            sementeDerivacao = semente;
            ReiniciarComSemente(sementeDerivacao);
            return true;
        }

        public void ReiniciarComSemente(int novaSemente)
        {
            if (config == null) return;

            sementeDerivacao = novaSemente;
            historico.Clear();
            passoAtual = 0;
            Terminou = false;

            UnityEngine.Random.State estadoBackup = UnityEngine.Random.state;
            UnityEngine.Random.InitState(sementeDerivacao);
            UnityEngine.Random.State estadoInicial = UnityEngine.Random.state;
            UnityEngine.Random.state = estadoBackup;

            List<string> simbolosIniciais = TokenizarPalavra(config.axioma);
            historico.Add(new EstadoPasso
            {
                simbolos = simbolosIniciais,
                estadoRngAntesDoPasso = estadoInicial
            });

            Terminou = !ExisteAlgumaProducaoAplicavel(simbolosIniciais);
        }

        public bool AvancarPasso()
        {
            if (config == null || historico.Count == 0)
                return false;

            if (passoAtual + 1 < historico.Count)
            {
                passoAtual++;
                Terminou = !ExisteAlgumaProducaoAplicavel(historico[passoAtual].simbolos);
                return true;
            }

            if (Terminou)
                return false;

            EstadoPasso estadoBase = historico[passoAtual];
            UnityEngine.Random.State estadoBackup = UnityEngine.Random.state;
            UnityEngine.Random.state = estadoBase.estadoRngAntesDoPasso;

            List<string> proximaPalavra = DerivarListaSimbolos(estadoBase.simbolos);
            UnityEngine.Random.State estadoAposPasso = UnityEngine.Random.state;

            UnityEngine.Random.state = estadoBackup;

            historico.Add(new EstadoPasso
            {
                simbolos = proximaPalavra,
                estadoRngAntesDoPasso = estadoAposPasso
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
            {
                if (p.predecessor == simbolo)
                    candidatas.Add(p);
            }
            return candidatas;
        }

        private bool ExisteAlgumaProducaoAplicavel(List<string> simbolos)
        {
            if (config == null || simbolos == null) return false;

            foreach (string s in simbolos)
            {
                foreach (var p in config.producoes)
                {
                    if (p.predecessor == s)
                        return true;
                }
            }
            return false;
        }

        private List<string> DerivarListaSimbolos(List<string> entrada)
        {
            var saida = new List<string>();

            foreach (string simbolo in entrada)
            {
                List<ProducaoEstocastica> candidatas = ObterProducoesPara(simbolo);
                if (candidatas.Count == 0)
                {
                    saida.Add(simbolo);
                    continue;
                }

                ProducaoEstocastica escolhida = SortearPorPeso(candidatas);
                saida.AddRange(escolhida.sucessor);
            }

            return saida;
        }

        private static ProducaoEstocastica SortearPorPeso(List<ProducaoEstocastica> candidatas)
        {
            int somaPesos = 0;
            foreach (var c in candidatas)
                somaPesos += Math.Max(0, c.peso);

            if (somaPesos <= 0)
                return candidatas[0];

            int sorteio = UnityEngine.Random.Range(0, somaPesos);
            int acumulado = 0;

            foreach (var c in candidatas)
            {
                acumulado += Math.Max(0, c.peso);
                if (sorteio < acumulado)
                    return c;
            }

            return candidatas[candidatas.Count - 1];
        }

        public static List<string> TokenizarPalavra(string palavra)
        {
            var tokens = new List<string>();
            if (string.IsNullOrWhiteSpace(palavra))
                return tokens;

            string[] partes = palavra.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string parte in partes)
            {
                // Normalmente os símbolos no ficheiro vêm separados por espaço (2 caracteres ou '[' / ']'),
                // mas se vierem colados com '[' ou ']' separamos com segurança.
                int i = 0;
                while (i < parte.Length)
                {
                    if (parte[i] == '[' || parte[i] == ']')
                    {
                        tokens.Add(parte[i].ToString());
                        i++;
                    }
                    else if (i + 1 < parte.Length && parte[i + 1] != '[' && parte[i + 1] != ']')
                    {
                        tokens.Add(parte.Substring(i, 2));
                        i += 2;
                    }
                    else
                    {
                        tokens.Add(parte[i].ToString());
                        i++;
                    }
                }
            }

            return tokens;
        }
    }
}