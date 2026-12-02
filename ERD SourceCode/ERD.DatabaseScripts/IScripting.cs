using ERD.Base;
using ERD.Models;

namespace ERD.Viewer.Database
{
    internal interface IScripting
    {
        DatabaseTypeEnum DatabaseScriptingType
        {
            get;
        }

        string ScriptMerge(TableModel tableModel, string[] matchOnColumns, string csvFile, char delimiter, bool mergeIdentityValues, bool embedDataInSQL,
            bool mergeInser, bool mergeUpdate, bool mergeDelete);

        string ScriptTableCreate(TableModel table);

        string CreateSchema(string schemaName);

        string BuildeColumnCreate(string schemaName, string tableName, ColumnObjectModel column);

        string BuildColumnAlter(string tableName, ColumnObjectModel column);

        string BuildColumnIndexing(TableModel table);

        string BuildForeignKey(TableModel table);

        string DropForeignKey(string schema, string tableName, string constaintName);

        string DropTable(TableModel table);

        string DropColumn(string schema, string tableName, string columnName);

        string DropColumnIndex(string indexName, string tableName);

        string DatabaseDataType(ColumnObjectModel column);

        string DatafieldLength(ColumnObjectModel column);
    }
}
