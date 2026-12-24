using ERD.DatabaseScripts.Engineering;
using ERD.Models;
using GeneralExtensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using WPF.Tools.Functions;

namespace ERD.DatabaseScripts.Compare
{
    public class DatabaseCompare
    {
        private Dispatcher dispatcher;

        private ReverseEngineer reverse;

        private Dictionary<string, TableModel> canvasTables;

        private Dictionary<string, TableModel> databaseTables;

        private List<CompareResultModel> result = new List<CompareResultModel>();

        public DatabaseCompare(Dispatcher applicationDispatcher)
        {
            this.dispatcher = applicationDispatcher;
        }

        public List<CompareResultModel> RunComparison(List<TableModel> tablesList)
        {
            this.canvasTables = tablesList
                .ToDictionary(d => $"{d.SchemaName.ToLower()}.{d.TableName.ToLower()}", StringComparer.OrdinalIgnoreCase);

            this.reverse = new ReverseEngineer(this.dispatcher);

            this.databaseTables = reverse.GetTables()
                .ToDictionary(d => $"{d.SchemaName.ToLower()}.{d.TableName.ToLower()}", StringComparer.OrdinalIgnoreCase);

            this.CheckTables();

            this.CheckColumns();

            this.CheckRelations();

            return this.result;
        }

        private void CheckTables()
        {
            foreach (KeyValuePair<string, TableModel> fromDatabase in this.databaseTables)
            {
                EventParser.ParseMessage(this, dispatcher, fromDatabase.Value.TableName, $"Compare Table {fromDatabase.Value.TableName} from Database to ERD");

                if (!this.canvasTables.ContainsKey(fromDatabase.Key))
                {
                    this.result.Add(new CompareResultModel
                    {
                        TableObject = fromDatabase.Value,
                        ObjectName = fromDatabase.Value.TableName,
                        Message = "Table exist in Database but not on ERD Model.",
                        ObjectType = ObjectTypeEnum.Table,
                        ObjectAction = ObjectActionEnum.DropFromDatabase
                    });
                }
            }

            foreach (KeyValuePair<string, TableModel> fromCanvas in this.canvasTables)
            {
                EventParser.ParseMessage(this, dispatcher, fromCanvas.Value.TableName, $"Compare Table {fromCanvas.Value.TableName} from ERD to Database");

                if (!this.databaseTables.ContainsKey(fromCanvas.Key))
                {
                    this.result.Add(new CompareResultModel
                    {
                        TableObject = fromCanvas.Value,
                        ObjectName = fromCanvas.Value.TableName,
                        Message = "Table exists on ERD Model but not in Database.",
                        ObjectType = ObjectTypeEnum.Table,
                        ObjectAction = ObjectActionEnum.CreateInDatabase
                    });
                }
            }
        }

        private void CheckColumns()
        {
            string[] databaseTableNames = this.databaseTables.Select(tn => tn.Value.TableName).ToArray();

            string[] erdTableNames = this.canvasTables.Select(tn => tn.Value.TableName).ToArray();

            Dictionary<string, List<ColumnObjectModel>> fromDatabaseList = this.reverse.GetInTableColumns(databaseTableNames);

            Dictionary<string, List<ColumnObjectModel>> fromErdList = this.reverse.GetInTableColumns(erdTableNames);

            foreach (KeyValuePair<string, TableModel> fromDatabase in this.databaseTables)
            {
                EventParser.ParseMessage(this, dispatcher, "Getting Columns", fromDatabase.Value.TableName);

                fromDatabase.Value.Columns = fromDatabaseList[fromDatabase.Value.TableName].ToArray();
                
                TableModel? fromCanvas = this.canvasTables.ContainsKey(fromDatabase.Key) ?
                    this.canvasTables[fromDatabase.Key] : null;

                if (fromCanvas == null ||
                    fromCanvas.ErdSegmentModelName.IsNullEmptyOrWhiteSpace())
                {
                    // This was catched in this.CheckTables() 
                    continue;
                }

                if (fromCanvas.ErdSegmentModelName.IsNullEmptyOrWhiteSpace())
                {
                    // The table is not on A Canvas, but was read on startup
                    // We need the columns though
                    fromCanvas.Columns = fromErdList[fromDatabase.Value.TableName].ToArray();
                    //this.reverse.GetTableColumns(fromDatabase.TableName).ToArray();
                }

                #region COMPARE DATABASE COLUMNS TO MODEL

                foreach (ColumnObjectModel databaseColumn in fromDatabase.Value.Columns)
                {
                    ColumnObjectModel canvasColummn = fromCanvas.Columns.FirstOrDefault(dc => dc.ColumnName.Equals(databaseColumn.ColumnName, StringComparison.OrdinalIgnoreCase));

                    if (canvasColummn == null)
                    {
                        this.result.Add(new CompareResultModel
                        {
                            TableObject = fromDatabase.Value,
                            ObjectName = databaseColumn.ColumnName,
                            Message = "Column Exist in Database but not on ERD Model.",
                            ObjectType = ObjectTypeEnum.Column,
                            ObjectAction = ObjectActionEnum.DropFromDatabase
                        });

                        continue;
                    }
                    else if (databaseColumn.DataType != canvasColummn.DataType)
                    {
                        this.result.Add(new CompareResultModel
                        {
                            TableObject = fromCanvas,
                            ObjectName = canvasColummn.ColumnName,
                            Message = $"Data Type differs; Database Data Type {databaseColumn.DataType}; ERD Model Data Type{canvasColummn.DataType}.",
                            ObjectType = ObjectTypeEnum.Column,
                            ObjectAction = ObjectActionEnum.AlterDatabase
                        });
                    }

                    if (databaseColumn.IsIndexed != canvasColummn.IsIndexed)
                    {
                        this.result.Add(new CompareResultModel
                        {
                            TableObject = fromCanvas,
                            ObjectName = canvasColummn.ColumnName,
                            Message = $"Indexing differs; Database Is Indexed {databaseColumn.IsIndexed}; ERD Model Is Indexed {canvasColummn.IsIndexed}.",
                            ObjectType = ObjectTypeEnum.ColumnIndex,
                            ObjectAction = ObjectActionEnum.AlterDatabase
                        });
                    }
                }

                #endregion

                #region COMPARE DATABASE COLUMNS TO MODEL

                foreach (ColumnObjectModel canvasColumn in fromCanvas.Columns)
                {
                    ColumnObjectModel databaseColummn = fromDatabase.Value.Columns.FirstOrDefault(dc => dc.ColumnName.Equals(canvasColumn.ColumnName, StringComparison.OrdinalIgnoreCase));

                    if (databaseColummn == null)
                    {
                        this.result.Add(new CompareResultModel
                        {
                            TableObject = fromCanvas,
                            ObjectName = canvasColumn.ColumnName,
                            Message = "Column Exist on ERD Model Database but not in Database.",
                            ObjectType = ObjectTypeEnum.Column,
                            ObjectAction = ObjectActionEnum.CreateInDatabase
                        });
                    }
                }

                #endregion
            }
        }

        private void CheckRelations()
        {
            foreach (KeyValuePair<string, TableModel> fromDatabase in this.databaseTables.Where(fk => fk.Value.Columns.Any(col => col.IsForeignkey)))
            {
                EventParser.ParseMessage(this, dispatcher, fromDatabase.Value.TableName, $"Compare Table {fromDatabase.Value.TableName} Foreign Constraints");

                Dictionary<string, List<ForeignKeyObjectModel>> databaseForeignkeyStructure = fromDatabase.Value.Columns
                  .Where(dk => dk.IsForeignkey)
                  .SelectMany(col => col.ForeignKeys)
                  .Where(g => g.IsVertualRelation == false)
                  .GroupBy(dg => dg.ForeignKeyTable.ToUpper())
                  .ToDictionary(dd => dd.Key, dd => dd.ToList());

                foreach (KeyValuePair<string, List<ForeignKeyObjectModel>> keyPair in databaseForeignkeyStructure)
                {
                    TableModel? canvasKeyTable = this.canvasTables.ContainsKey(fromDatabase.Key) ?
                        this.canvasTables[fromDatabase.Key] : null;

                    if (canvasKeyTable == null)
                    { // This was handled in the Table Comparison
                        continue;
                    }

                    foreach (ForeignKeyObjectModel databaseColumn in keyPair.Value)
                    {
                        ColumnObjectModel canvasColumn = canvasKeyTable.Columns.FirstOrDefault(cc => cc.ColumnName.Equals(databaseColumn.LocalColumnName, StringComparison.OrdinalIgnoreCase));

                        if (canvasColumn == null)
                        { // This was handled in the Column Comparison
                            continue;
                        }

                        if (canvasColumn.ForeignKeys.Any(ck => ck.ForeignKeyColumn.Equals(databaseColumn.ForeignKeyColumn, StringComparison.OrdinalIgnoreCase)) == false)
                        {
                            this.result.Add(new CompareResultModel
                            {
                                TableObject = fromDatabase.Value,
                                ObjectName = databaseColumn.ForeignConstraintName,
                                Message = $"Foreign Key Constraint Exist in Database Model but not on ERD Model. ({databaseColumn.LocalColumnName})",
                                ObjectType = ObjectTypeEnum.ForeignKeyConstraint,
                                ObjectAction = ObjectActionEnum.DropFromDatabase
                            });
                        }
                    }
                }
            }

            foreach (KeyValuePair<string, TableModel> fromCanvas in this.canvasTables.Where(fk => fk.Value.Columns.Any(col => col.IsForeignkey)))
            {
                EventParser.ParseMessage(this, dispatcher, fromCanvas.Value.TableName, $"Compare Table {fromCanvas.Value.TableName} Foreign Constraints");

                Dictionary<string, List<ForeignKeyObjectModel>> canvasForeignkeyStructure = fromCanvas.Value.Columns
                  .Where(dk => dk.IsForeignkey)
                  .SelectMany(col => col.ForeignKeys)
                  .Where(g => g.IsVertualRelation == false)
                  .GroupBy(dg => dg.ForeignKeyTable.ToUpper())
                  .ToDictionary(dd => dd.Key, dd => dd.ToList());

                foreach (KeyValuePair<string, List<ForeignKeyObjectModel>> keyPair in canvasForeignkeyStructure)
                {
                    TableModel canvasKeyTable = this.databaseTables.ContainsKey(fromCanvas.Key) ?
                        this.databaseTables[fromCanvas.Key] : null;

                    if (canvasKeyTable == null)
                    { // This was handled in the Table Comparison
                        continue;
                    }

                    foreach (ForeignKeyObjectModel databaseColumn in keyPair.Value)
                    {
                        ColumnObjectModel canvasColumn = canvasKeyTable.Columns.FirstOrDefault(cc => cc.ColumnName.Equals(databaseColumn.LocalColumnName, StringComparison.OrdinalIgnoreCase));

                        if (canvasColumn == null)
                        { // This was handled in the Column Comparison
                            continue;
                        }

                        if (canvasColumn.ForeignKeys.Any(ck => ck.ForeignKeyColumn.Equals(databaseColumn.ForeignKeyColumn, StringComparison.OrdinalIgnoreCase)) == false)
                        {
                            this.result.Add(new CompareResultModel
                            {
                                TableObject = fromCanvas.Value,
                                ObjectName = databaseColumn.ForeignConstraintName,
                                Message = $"Foreign Key Constraint Exist on ERD Model but not in Database. ({databaseColumn.LocalColumnName})",
                                ObjectType = ObjectTypeEnum.ForeignKeyConstraint,
                                ObjectAction = ObjectActionEnum.CreateInDatabase
                            });
                        }
                    }
                }
            }
        }
    }
}
