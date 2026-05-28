using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace Wps_Dao_2026
{
    internal abstract class StatementGenerator
    {
        protected string ValueToString(object value)
        {
            if (value == null || value == DBNull.Value)
                return "NULL";

            CultureInfo cultura = new CultureInfo("en-US");

            if (value is DateTime dateTime)
                return "'" + dateTime.ToString("yyyy-MM-dd HH:mm:ss.fff") + "'";

            if (value is TimeSpan timeSpan)
                return "'" + timeSpan.ToString() + "'";

            if (value is string || value is char)
                return "'" + value.ToString().Replace("'", "''") + "'";

            if (value is bool boolean)
                return boolean ? "1" : "0";

            if (value.GetType().IsEnum)
                return Convert.ToInt32(value).ToString();

            return string.Format(cultura, "{0}", value);
        }

        protected string GetTableName(Type type)
        {
            // Se a classe tiver um nome específico diferente da tabela, trata aqui
            string name = type.Name;
            if (name == "Produto") return "Produtos";
            if (name == "LojasPrecoVenda") return "LojasPrecoVenda";
            if (name == "Orcamento") return "VendasOrcamentos";
            return name;
        }

        // Obtém propriedades válidas para banco (ignora listas de relacionamento e objetos complexos)
        protected List<PropertyInfo> GetValidProperties(Type type)
        {
            return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite &&
                           (p.PropertyType.IsValueType ||
                            p.PropertyType == typeof(string) ||
                            p.PropertyType == typeof(byte[])))
                .ToList();
        }

        protected string GetKeysWhere(Type table)
        {
            // Padroniza que a chave primária se chama "Id" ou "id" ou "Id" + Nome da classe
            var props = GetValidProperties(table);
            var keyProp = props.FirstOrDefault(p => p.Name.ToLower() == "id")
                          ?? props.FirstOrDefault(p => p.Name.ToLower().EndsWith("id"));

            if (keyProp == null)
                throw new Exception($"Nenhuma chave primária encontrada para a classe {table.Name}");

            return $"{keyProp.Name} = {{0}}";
        }

        protected object GetKeyValue<T>(T objeto)
        {
            var props = GetValidProperties(typeof(T));
            var keyProp = props.FirstOrDefault(p => p.Name.ToLower() == "id")
                          ?? props.FirstOrDefault(p => p.Name.ToLower().EndsWith("id"));

            if (keyProp == null)
                return null;

            return keyProp.GetValue(objeto);
        }
    }
}