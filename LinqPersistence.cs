using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using Wps_Encrypt; // Sua DLL original de segurança referenciada no projeto do DAO

namespace Wps_Dao_2026
{
    // 🟢 DTO para mapear exatamente a árvore estruturada que o ERP vai devolver
    public class ProdutoFeiraErp
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Descricao { get; set; }
        public double PrecoVenda { get; set; }
        public int IdSubGrupo { get; set; }
        public string NomeSubGrupo { get; set; }
        public string NomeGrupo { get; set; }
    }

    public class LinqPersistence : IDisposable
    {
        private IDbConnection _connection;
        private string path;

        public LinqPersistence()
        {
            DefinirCaminhoXml();
            CreateInstanceDataContext();
        }

        private void DefinirCaminhoXml()
        {
            string caminhoBase = AppDomain.CurrentDomain.BaseDirectory + @"\Contents\xmlconnection.xml";

            if (File.Exists(caminhoBase))
            {
                path = caminhoBase;
            }
            else
            {
                DirectoryInfo directoryInfo = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
                DirectoryInfo parentDirectory = directoryInfo.Parent;
                if (parentDirectory != null)
                {
                    path = parentDirectory.FullName + @"\Contents\xmlconnection.xml";
                }
                else
                {
                    path = caminhoBase;
                }
            }
        }

        private void CreateInstanceDataContext()
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($">>>>> Arquivo xmlconnection não encontrado em: {path} <<<<<");
            }

            XmlDocument xmlFile = new XmlDocument();
            xmlFile.Load(path);

            try
            {
                XmlNode connectionStringsNode = xmlFile.SelectSingleNode("/config/appSettings/add[@key='connectionStrings']");
                XmlNode publicKeyNode = xmlFile.SelectSingleNode("/config/appSettings/add[@key='public_key']");
                XmlNode serverNode = xmlFile.SelectSingleNode("/config/connection/server");
                XmlNode databaseNode = xmlFile.SelectSingleNode("/config/connection/database");

                if (connectionStringsNode == null || publicKeyNode == null || serverNode == null || databaseNode == null)
                {
                    throw new Exception("Estrutura do xmlconnection.xml inválida.");
                }

                string _sconnection = connectionStringsNode.Attributes["value"]?.Value ?? connectionStringsNode.InnerText;
                string publicKey = publicKeyNode.Attributes["value"]?.Value ?? publicKeyNode.InnerText;
                string _password = "***WPS***" + publicKey;

                string _passwordDecrypt = new Decryptation().DecryptString(_sconnection, _password);
                string[] valores = _passwordDecrypt.Split(';');

                string user = valores[0].Trim().Substring(5);
                string password = valores[1].Trim().Substring(9);

                string serverName = serverNode.InnerText;
                string dataBaseName = databaseNode.InnerText;

                StringBuilder connectionString = new StringBuilder();
                connectionString.Append($"Server={serverName};");
                connectionString.Append($"Initial Catalog={dataBaseName};");
                connectionString.Append($"User Id={user};");
                connectionString.Append($"Password={password};");
                connectionString.Append("TrustServerCertificate=True;");

                _connection = new SqlConnection(connectionString.ToString());
                _connection.Open();
            }
            catch (Exception ex)
            {
                throw new Exception($"Falha na descriptografia ou abertura do banco principal: {ex.Message}", ex);
            }
        }

        public List<T> Select<T>() where T : class
        {
            string nomeClasse = typeof(T).Name;
            string sql = "";

            // 🟢 IDENTIFICA SE A BUSCA É A NOVA ESTRUTURA DA LINHA 'FM' DA FORMOBILE
            if (nomeClasse == "ProdutoFeiraErp")
            {
                sql = @"
                        SELECT 
                            p.IdProduto AS Id, 
                            p.CodProduto AS Codigo, 
                            p.Descricao AS Descricao, 
                            ISNULL(pv.custoFabricacao, 0) AS PrecoVenda, 
                            pg.IdSubGrupo AS IdSubGrupo, 
                            pg.SubGrupo AS NomeSubGrupo, 
                            g.ProdGrupo AS NomeGrupo
                        FROM dbo.Produtos p
                        INNER JOIN dbo.ProdLinhas l ON l.IdLinha = p.Linha
                        INNER JOIN dbo.ProdGrupos g ON g.IdGrupo = p.Grupo
                        INNER JOIN dbo.ProdSubGrupos pg ON pg.IdSubGrupo = p.SubGrupo
                        LEFT JOIN dbo.LojasPrecoVenda pv ON pv.Produto = p.IdProduto AND pv.Empresa = 1 
                        WHERE l.Linha = 'FM'";
            }
            else if (nomeClasse == "Produto")
            {
                sql = @"SELECT 
                            IdProduto AS id, 
                            CodProduto AS codProduto, 
                            codigoExterno, 
                            Descricao AS descricao, 
                            Tipo AS tipo,
                            Conferido AS conferido 
                        FROM dbo.Produtos";
            }
            else if (nomeClasse == "LojasPrecoVenda")
            {
                sql = @"SELECT 
                            IdDedução AS id, 
                            Produto AS produto, 
                            Empresa AS empresa, 
                            custoFabricacao, 
                            Deduções AS deducao, 
                            empresaFornecedora, 
                            empresaFaturamento, 
                            aliquotaIpi 
                        FROM dbo.LojasPrecoVenda";
            }
            else
            {
                sql = $"SELECT * FROM {nomeClasse}";
            }

            try
            {
                return _connection.Query<T>(sql).ToList();
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[QUERY FALHOU]: {sql}");
                throw new Exception($"Erro ao executar a query para a classe {nomeClasse}. Query executada: {sql}. Erro: {ex.Message}", ex);
            }
        }

        public void Dispose()
        {
            if (_connection != null)
            {
                if (_connection.State == ConnectionState.Open) _connection.Close();
                _connection.Dispose();
                _connection = null;
            }
        }
    }
}