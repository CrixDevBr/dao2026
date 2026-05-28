using System;
using System.Collections.Generic;
using System.Linq;

namespace Wps_Dao_2026
{
    internal class InsertGenerator : StatementGenerator
    {
        public string GenerateInsert<T>(T objeto)
        {
            try
            {
                Type tabela = typeof(T);
                string mappedTableName = GetTableName(tabela);

                var props = GetValidProperties(tabela)
                    .Where(p => p.Name.ToLower() != "id") // Ignora ID Identity auto-incremento
                    .ToList();

                List<string> fields = props.Select(p => p.Name).ToList();
                List<string> values = props.Select(p => ValueToString(p.GetValue(objeto))).ToList();

                string fieldsStr = string.Join(", ", fields);
                string valuesStr = string.Join(", ", values);

                return $"INSERT INTO {mappedTableName} ({fieldsStr}) VALUES ({valuesStr}); ";
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro no InsertGenerator2026: {ex.Message}", ex);
            }
        }

        public string GenerateInsert<T>(List<T> lObjetos)
        {
            if (lObjetos == null || !lObjetos.Any()) return string.Empty;

            List<string> commands = lObjetos.Select(GenerateInsert).ToList();
            return string.Join("\n", commands);
        }
    }
}