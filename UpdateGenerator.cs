using System;
using System.Collections.Generic;
using System.Linq;

namespace Wps_Dao_2026
{
    internal class UpdateGenerator : StatementGenerator
    {
        public string GenerateUpdate<T>(T objeto)
        {
            try
            {
                Type tabela = typeof(T);
                string mappedTableName = GetTableName(tabela);

                var props = GetValidProperties(tabela).Where(p => p.Name.ToLower() != "id").ToList();

                List<string> sets = props.Select(p => $"{p.Name} = {ValueToString(p.GetValue(objeto))}").ToList();
                string setsStr = string.Join(", ", sets);

                string whereStr = string.Format(GetKeysWhere(tabela), ValueToString(GetKeyValue(objeto)));

                return $"UPDATE {mappedTableName} SET {setsStr} WHERE {whereStr}; ";
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro no UpdateGenerator2026: {ex.Message}", ex);
            }
        }

        public string GenerateUpdate<T>(List<T> lObjetos)
        {
            if (lObjetos == null || !lObjetos.Any()) return string.Empty;

            List<string> commands = lObjetos.Select(GenerateUpdate).ToList();
            return string.Join("\n", commands);
        }
    }
}