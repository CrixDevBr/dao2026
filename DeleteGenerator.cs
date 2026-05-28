using System;
using System.Collections.Generic;
using System.Linq;

namespace Wps_Dao_2026
{
    internal class DeleteGenerator : StatementGenerator
    {
        public string GenerateDelete<T>(T objeto)
        {
            try
            {
                Type tabela = typeof(T);
                string mappedTableName = GetTableName(tabela);

                string whereStr = string.Format(GetKeysWhere(tabela), ValueToString(GetKeyValue(objeto)));

                return $"DELETE FROM {mappedTableName} WHERE {whereStr}; ";
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro no DeleteGenerator2026: {ex.Message}", ex);
            }
        }

        public string GenerateDelete<T>(List<T> lObjetos)
        {
            if (lObjetos == null || !lObjetos.Any()) return string.Empty;

            List<string> commands = lObjetos.Select(GenerateDelete).ToList();
            return string.Join("\n", commands);
        }
    }
}