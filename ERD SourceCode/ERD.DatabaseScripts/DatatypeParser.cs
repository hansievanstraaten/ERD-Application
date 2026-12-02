using ERD.Base;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace ERD.DatabaseScripts
{
    public static class DatatypeParser
    {
        public static bool IsNumericType(SqlDbType? t)
        {
            if (!t.HasValue) return false;
            switch (t.Value)
            {
                case SqlDbType.BigInt:
                case SqlDbType.Int:
                case SqlDbType.SmallInt:
                case SqlDbType.TinyInt:
                case SqlDbType.Decimal:
                case SqlDbType.Money:
                case SqlDbType.SmallMoney:
                case SqlDbType.Float:
                case SqlDbType.Real:
                    return true;
                case SqlDbType.Bit:
                default:
                    return false;
            }
        }

        public static bool IsBooleanType(SqlDbType? t)
        {
            if (!t.HasValue) return false;
            switch (t.Value)
            {
                case SqlDbType.Bit:
                    return true;
                default:
                    return false;
            }
        }

        public static bool CanIndex(SqlDbType? value)
        {
            if (!value.HasValue) return false;
            switch(value.Value)
            {
                case SqlDbType.Image:
                case SqlDbType.NText:
                case SqlDbType.Text:
                case SqlDbType.Structured:
                case SqlDbType.Variant:
                case SqlDbType.Xml:
                    return false;
                default:
                    return true;
            }
        }

        public static SqlDbType ParseSqlDbType(DatabaseTypeEnum databaseType, string value)
        {
            switch(databaseType)
            {
                case DatabaseTypeEnum.POSTGRES:
                    return ParsePostgressToSqlDbType(value);                
                default:
                    throw new NotSupportedException($"Database type {databaseType} is not supported.");
            }
        }

        private static SqlDbType ParsePostgressToSqlDbType(string value)
        {
            // Postgres-aware type mapping to System.Data.SqlDbType
            if (string.IsNullOrWhiteSpace(value))
            {
                return SqlDbType.VarChar;
            }

            string v = value.Trim().ToLowerInvariant();

            // Normalize common forms (e.g., "character varying", "timestamp with time zone")
            // Check for prefix forms first to handle size/precision suffixes like varchar(50), numeric(10,2)
            if (v.StartsWith("character varying") || v.StartsWith("varchar") || v.StartsWith("character") || v.StartsWith("char") || v == "text")
            {
                return SqlDbType.VarChar;
            }

            if (v == "boolean" || v == "bool")
            {
                return SqlDbType.Bit;
            }

            if (v.StartsWith("bytea"))
            {
                return SqlDbType.VarBinary;
            }

            if (v.StartsWith("bigint") || v.StartsWith("int8") || v.StartsWith("bigserial") || v.StartsWith("serial8"))
            {
                return SqlDbType.BigInt;
            }

            if (v.StartsWith("integer") || v == "int" || v.StartsWith("int4") || v.StartsWith("serial"))
            {
                return SqlDbType.Int;
            }

            if (v.StartsWith("smallint") || v.StartsWith("int2") || v.StartsWith("smallserial"))
            {
                return SqlDbType.SmallInt;
            }

            if (v.StartsWith("numeric") || v.StartsWith("decimal"))
            {
                return SqlDbType.Decimal;
            }

            if (v.StartsWith("real") || v.StartsWith("float4"))
            {
                return SqlDbType.Real;
            }

            if (v.StartsWith("double precision") || v.StartsWith("float8"))
            {
                // Map double precision to Float to represent 8-byte floating point
                return SqlDbType.Float;
            }

            if (v.StartsWith("money"))
            {
                return SqlDbType.Money;
            }

            if (v.StartsWith("date"))
            {
                return SqlDbType.Date;
            }

            // time without timezone
            if (v.StartsWith("time") && !v.Contains("zone") && !v.Contains("stamp"))
            {
                return SqlDbType.Time;
            }

            // timestamp without time zone
            if (v.StartsWith("timestamp") && !v.Contains("with time zone") && !v.Contains("timestamptz"))
            {
                return SqlDbType.DateTime;
            }

            // timestamp with time zone / timestamptz
            if (v.StartsWith("timestamptz") || v.Contains("with time zone") || v.StartsWith("timestamp with time zone"))
            {
                return SqlDbType.DateTimeOffset;
            }

            if (v.StartsWith("interval"))
            {
                return SqlDbType.VarChar;
            }

            if (v.StartsWith("uuid"))
            {
                return SqlDbType.UniqueIdentifier;
            }

            if (v.StartsWith("json") || v.StartsWith("jsonb"))
            {
                // JSON types map to text/varchar in the model
                return SqlDbType.VarChar;
            }

            if (v.StartsWith("xml"))
            {
                return SqlDbType.Xml;
            }

            if (v.StartsWith("bit"))
            {
                return SqlDbType.Bit;
            }

            if (v.StartsWith("varbit"))
            {
                return SqlDbType.VarBinary;
            }

            // Fallbacks for unknown or custom types
            switch (v)
            {
                case "inet":
                case "cidr":
                case "macaddr":
                    return SqlDbType.VarChar;
                default:
                    return SqlDbType.VarChar;
            }
        }
    }
}
