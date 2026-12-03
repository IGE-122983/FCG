using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SistemaPlanetario.Fase2
{
    [Serializable]
    public struct ParametrosOrbitais
    {
        public float velocidadeRotacao; // alfa (rad/s)
        public float velocidadeOrbita;  // beta (rad/s)
    }

    [Serializable]
    public class ProducaoEstocastica
    {
        public int peso;
        public string predecessor;
        public List<string> sucessor = new List<string>();
        public List<ParametrosOrbitais> orbitasSucessor = new List<ParametrosOrbitais>();

        public string SucessorFormatado => string.Join(" ", sucessor);
    }

    [Serializable]
    public class ConfiguracaoFase2
    {
        // Linha 1: c, a
        public float deslocamentoC;
        public float anguloA;

        // Linha 2: me, mp, ml (kg)
        public int massaEstrela;
        public int massaPlaneta;
        public int massaLua;

        // Linha 3: massa da nave
        public float massaNave;

        // Linha 4: re, rp, rl (m)
        public float raioEstrela;
        public float raioPlaneta;
        public float raioLua;

        // Linha 5: dg, dr
        public float larguraGasDg;
        public float larguraRochasDr;

        // Linha 6: G
        public float constanteGravitacionalG;

        // Linha 7: axioma
        public string axioma;

        // Linha 8: número de produções
        public int numeroProducoesDeclarado;

        public List<ProducaoEstocastica> producoes = new List<ProducaoEstocastica>();

        public static bool CarregarFicheiro(TextAsset ficheiro, out ConfiguracaoFase2 config, out string erro)
        {
            config = null;
            erro = null;

            if (ficheiro == null)
            {
                erro = "Ficheiro de configuração não atribuído.";
                return false;
            }

            string[] linhasRaw = ficheiro.text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            List<string> linhas = new List<string>();
            foreach (string l in linhasRaw)
            {
                string limpa = l.Trim();
                if (!string.IsNullOrEmpty(limpa))
                    linhas.Add(limpa);
            }

            if (linhas.Count < 8)
            {
                erro = "Ficheiro de configuração incompleto (esperadas pelo menos 8 linhas).";
                return false;
            }

            CultureInfo inv = CultureInfo.InvariantCulture;
            config = new ConfiguracaoFase2();
            int idx = 0;

            try
            {
                // Linha 1: c a
                string[] l1 = SplitEspacos(linhas[idx++]);
                if (l1.Length < 2)
                {
                    erro = "Linha 1 inválida (esperados c e alpha).";
                    return false;
                }
                config.deslocamentoC = float.Parse(l1[0], inv);
                config.anguloA = float.Parse(l1[1], inv);

                // Linha 2: me mp ml
                string[] l2 = SplitEspacos(linhas[idx++]);
                if (l2.Length < 3)
                {
                    erro = "Linha 2 inválida (esperadas massas me, mp e ml).";
                    return false;
                }
                config.massaEstrela = int.Parse(l2[0], inv);
                config.massaPlaneta = int.Parse(l2[1], inv);
                config.massaLua = int.Parse(l2[2], inv);

                // Linha 3: massa da nave
                string[] l3 = SplitEspacos(linhas[idx++]);
                if (l3.Length < 1)
                {
                    erro = "Linha 3 inválida (esperada massa da nave).";
                    return false;
                }
                config.massaNave = float.Parse(l3[0], inv);

                // Linha 4: re rp rl
                string[] l4 = SplitEspacos(linhas[idx++]);
                if (l4.Length < 3)
                {
                    erro = "Linha 4 inválida (esperados raios re, rp e rl).";
                    return false;
                }
                config.raioEstrela = float.Parse(l4[0], inv);
                config.raioPlaneta = float.Parse(l4[1], inv);
                config.raioLua = float.Parse(l4[2], inv);

                // Linha 5: dg dr
                string[] l5 = SplitEspacos(linhas[idx++]);
                if (l5.Length < 2)
                {
                    erro = "Linha 5 inválida (esperadas larguras radiais dg e dr).";
                    return false;
                }
                config.larguraGasDg = float.Parse(l5[0], inv);
                config.larguraRochasDr = float.Parse(l5[1], inv);

                // Linha 6: G
                string[] l6 = SplitEspacos(linhas[idx++]);
                if (l6.Length < 1)
                {
                    erro = "Linha 6 inválida (esperada constante gravitacional G).";
                    return false;
                }
                config.constanteGravitacionalG = float.Parse(l6[0], inv);

                // Linha 7: axioma
                config.axioma = linhas[idx++].Trim();
                if (string.IsNullOrEmpty(config.axioma))
                {
                    erro = "Linha 7 inválida (axioma vazio).";
                    return false;
                }

                // Linha 8: número de produções
                string[] l8 = SplitEspacos(linhas[idx++]);
                if (l8.Length < 1)
                {
                    erro = "Linha 8 inválida (esperado número de produções).";
                    return false;
                }
                config.numeroProducoesDeclarado = int.Parse(l8[0], inv);
                if (config.numeroProducoesDeclarado <= 0)
                {
                    erro = $"Número de produções declarado inválido ({config.numeroProducoesDeclarado}).";
                    return false;
                }

                // Produções
                while (idx < linhas.Count)
                {
                    string linhaProd = linhas[idx++];
                    int setaIdx = linhaProd.IndexOf("->", StringComparison.Ordinal);
                    if (setaIdx < 0)
                    {
                        erro = $"Linha de produção inválida (sem '->'): {linhaProd}";
                        return false;
                    }

                    string esquerda = linhaProd.Substring(0, setaIdx).Trim();
                    string direita = linhaProd.Substring(setaIdx + 2).Trim();

                    string[] cabecaTokens = SplitEspacos(esquerda);
                    if (cabecaTokens.Length != 2)
                    {
                        erro = $"Cabeça de produção inválida (esperado '<peso> <simbolo>'): {linhaProd}";
                        return false;
                    }

                    int peso = int.Parse(cabecaTokens[0], inv);
                    if (peso <= 0)
                    {
                        erro = $"O peso da produção tem de ser inteiro positivo (> 0): {linhaProd}";
                        return false;
                    }

                    string predecessor = cabecaTokens[1];
                    string[] corpoTokens = SplitEspacos(direita);
                    if (corpoTokens.Length == 0)
                    {
                        erro = $"Corpo de produção vazio: {linhaProd}";
                        return false;
                    }

                    var prod = new ProducaoEstocastica
                    {
                        peso = peso,
                        predecessor = predecessor,
                        sucessor = new List<string>(corpoTokens)
                    };

                    int totalOrbitaisNoCorpo = 0;
                    foreach (string simboloCorpo in corpoTokens)
                    {
                        if (EhSimboloOrbital(simboloCorpo))
                            totalOrbitaisNoCorpo++;
                    }

                    // Lê todas as linhas (alfa, beta) até à próxima produção ('->')
                    while (idx < linhas.Count && linhas[idx].IndexOf("->", StringComparison.Ordinal) < 0)
                    {
                        string linhaOrbita = linhas[idx++];
                        string[] ab = SplitEspacos(linhaOrbita);
                        if (ab.Length != 2 ||
                            !float.TryParse(ab[0], NumberStyles.Float, inv, out float alfa) ||
                            !float.TryParse(ab[1], NumberStyles.Float, inv, out float beta))
                        {
                            erro = $"Linha de parâmetros orbitais inválida após '{linhaProd}': '{linhaOrbita}' (esperados exatamente 2 números: alfa e beta).";
                            config = null;
                            return false;
                        }

                        prod.orbitasSucessor.Add(new ParametrosOrbitais
                        {
                            velocidadeRotacao = alfa,
                            velocidadeOrbita = beta
                        });
                    }

                    if (prod.orbitasSucessor.Count != totalOrbitaisNoCorpo)
                    {
                        erro = $"Número incorreto de linhas (alfa, beta) na produção '{linhaProd}': esperadas {totalOrbitaisNoCorpo}, encontradas {prod.orbitasSucessor.Count}.";
                        config = null;
                        return false;
                    }

                    config.producoes.Add(prod);
                }

                if (config.producoes.Count != config.numeroProducoesDeclarado)
                {
                    erro = $"Número de produções lidas ({config.producoes.Count}) difere do declarado na linha 8 ({config.numeroProducoesDeclarado}).";
                    config = null;
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                erro = $"Erro ao ler configuração: {ex.Message}";
                config = null;
                return false;
            }
        }

        public static bool EhSimboloOrbital(string simbolo)
        {
            return simbolo == "Pc" || simbolo == "Pb" || simbolo == "Pa" || simbolo == "La";
        }

        private static string[] SplitEspacos(string texto)
        {
            return texto.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}


