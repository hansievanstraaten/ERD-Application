# ERD.Viewer User Manual

This manual explains the user interface of **ERD.Viewer (ViSo-nice)** in simple terms, based on the menu and controls in `MainWindow.xaml`, and the windows/user controls opened from those actions.

## Document Index

- [1. Main Window Overview A](#1-main-window-overview)
- [2. Top Menu - Detailed Guide (Menu Order)](#2-top-menu---detailed-guide-menu-order)
  	- [File](#file)
    - [Project](#project)
    - [Git](#git)
    - [Database](#database)
    - [Build](#build)
    - [Report Builder](#report-builder)
    - [Help And About](#help-and-about)
- [3. Workspace Editing Areas](#3-workspace-editing-areas)
    - [Left Panel - Tools Stack](#left-panel---tools-stack)
    - [Left Panel - Database Tables List](#left-panel---database-tables-list)
    - [Workspace Tabs (Canvas Area)](#workspace-tabs-canvas-area)
- [4. Table and Relation Editing](#4-table-and-relation-editing)
    - [Table Object UI (inside a canvas)](#table-object-ui-inside-a-canvas)
    - [Relation Editing Flow](#relation-editing-flow)
- [5. Status, Locking, and Quick Start](#5-status-locking-and-quick-start)
    - [Status and Locking Behavior (User Visible)](#status-and-locking-behavior-user-visible)
    - [Practical Quick Start](#practical-quick-start)

---

## 1) Main Window Overview

When ERD.Viewer opens, you work in one main window with these areas:

- **Top Menu Bar**: File, Project, Git, Database, Build, Report Builder, Help And About.
- **Top Menu Action Label**: **Install Updates** appears when a newer version is available.
- **Left Panel (Tools)**: Drag-and-drop tools such as Table and Relation items.
- **Left Panel (Database Tables)**: Searchable list of tables known to the project.
- **Center/Right Workspace Tabs**: One tab per canvas (diagram segment), where tables and relations are visually edited.
- **Bottom Status Area**:
    - Active Git branch
    - Active database connection
    - Message area for warnings/status

---

## 2) Top Menu - Detailed Guide (Menu Order)

## File

### New Project
Opens **Project Setup** window.

Use this to create a new ERD project and define:
- Project metadata
- Default database connection
- Optional alternative connections

After saving, the app enables the working menus and loads tools/tables/canvas workflow.

### Open Project
Opens a file picker for `*.eprj` files and loads an existing project.

### Clone Repository
Opens a modal dialog titled **Clone Repository**.

Use this to:
- Provide repository URL/user/token details
- Choose local folder
- Clone and open the project automatically

If clone updates project credentials, ERD.Viewer may ask you to commit/push those changes.

### Save Project
Saves project and canvas changes.

### Exit
Closes the application and releases canvas locks.

### File-related fields
#### Project Setup (`ProjectSetup`)
- **Project Name**: Name of the ERD project.
- **File Directory**: Folder where project/canvas files are saved.
- **Allow Database Relations**: Enables database relation design tools.
- **Allow Virtual Relations**: Enables virtual relation design tools.
- **Keep Columns Unique**: Reuses column conventions across tables.
- **Lock Canvas on Editing**: Locks canvas while editing to reduce conflicts.

#### Default/Alternative Database fields
- **Database Type**: SQL / Postgres, etc. Controls available connection fields.
- **Server Name/Host**: Database server host.
- **Port**: Mainly relevant for Postgres.
- **Database Name**: Target database/schema container.
- **User Name** / **Password**: Login credentials.
- **Trusted Connection**: Use integrated security when supported.
- **SSL Mode**: Postgres SSL toggle.
- **Name** (alternative connection): Friendly key used in menus for this connection.

---

## Project

### Edit Project
Re-opens **Project Setup** for the currently loaded project.

### Add Project Canvas
Opens **Tab Setup** (`ErdTabSetup`) to define a new canvas/segment.

After confirmation, a new workspace tab is created.

### Project-related fields
#### Add/Edit Canvas (`ErdTabSetup` / Edit Canvas)
- **Tab Name**: Canvas tab display name.
- **Table Prefix**: Optional prefix auto-applied to new table names in that canvas.

---

## Git

### Fetch
Fetches remote changes and reports incoming change count.

### Pull
Opens **Pull Changes** dialog (identity input), then pulls changes.

If conflicts are detected, conflict resolution flow is triggered.

### Commit
Opens **Commit and Push Changes** dialog for commit details, then stages and commits.

### Push
Pushes local commits to a remote. If multiple remotes exist, prompts for remote selection.

### Pending Changes
Shows a formatted list of modified files in a **Monospaced Message Box** dialog.

### New Branch
Prompts for branch name and creates/checks out the branch.

### Get Remote Branch
Opens **Select Branch** dialog (remote branches), then creates local branch from selected remote.

### Change Branch
Opens **Select Branch** dialog (local branches), checks out selected branch, then reloads project if needed.

### Resolve Conflicts
Opens **Git Conflict Resolver** window.

When unresolved conflicts exist, the menu label includes the number of conflicting files, for example **Resolve Conflicts (3)**.

### View Branch History
Shows commit history in a **Monospaced Message Box** dialog.

### Manage Branches
Opens **Git Branch Manager** window.

In the branch list, right-click a local branch and choose **Delete Branch** to remove it. ERD.Viewer prevents deletion of the currently checked-out branch and asks for confirmation before deleting another local branch.

### Open in Browser
Opens the selected remote repository URL in a web browser.

### Git Credentials
Opens **Git Credentials** dialog.

Use this to update the stored Git username and password/token for the active project.

### Git-related fields
#### Clone Repository
- **Git Repository URL**: Remote repository URL.
- **Repository Local Path**: Local folder for clone.
- **User Name**: Optional auth user.
- **Password or Personal Access Token**: Optional auth token/password.

#### Pull/Commit identity
- **User Name**: Current OS user (read-only in identity dialog).
- **Email**: Commit/pull identity email.

#### Commit
- **Comment**: Commit message.

#### Remote/Branch selection
- **Remote Name**: Select target remote for push/open.
- **Branch**: Select local or remote branch depending on dialog.

#### Git Credentials
- **User Name**: Stored Git username for this project.
- **Password or Personal Access Token**: Stored Git password/token for this project.

### Git tools and dialogs
- **GitConflictResolver**: compare incoming/local/merged text, view the conflict count, and accept merge output.
- **GitBranchManager**: browse branches, inspect history, inspect changed files/content, checkout branches, and delete local branches (except the current branch) through the branch context menu.
- **MonospacedMessageBox**: fixed-width text view used for pending changes/history lists.

---

## Database

These actions are connection-specific (items are generated per available connection).

### Get DB Tables
Runs reverse engineering and loads table metadata from the selected database into the left table list.

### Refresh Canvases From DB
Refreshes table/column metadata from database for tables already used in canvases.

### Compare to DB
Compares ERD model vs. database and opens **Compare Results** window if differences exist.

### Forward Engineer
Builds/applies schema changes from ERD model to selected database.

### Script Changes
Generates scripts for schema changes (without direct execute mode).

### Database browsing/export
- **BrowseData**: execute SQL and inspect results (supports F5 execution in query mode).
- **ExportManager**: export/migrate table data with merge options.
- **CompreResults**: list ERD vs DB differences, script changes, and edit discrepancy entries.

### Database export fields (`ExportManager`)
- **Source**: Read source connection.
- **Destination**: Destination connection or file mode.
- **Output Directory**: Folder for exported files.
- **Data rows max limit**: Optional row limit (0 = no limit).
- **Data Delimiter**: Delimiter for file generation.
- **Merge Identity Values**: Include identity values in merge logic.
- **Place Data In SQL**: Execute/generated SQL placement behavior.
- **Update existing rows in target**: Enables `MERGE UPDATE` behavior.
- **Insert new rows in target**: Enables `MERGE INSERT` behavior.
- **Delete unmatched row from target**: Enables delete behavior.

---

## Build

Download saple project here https://github.com/hansievanstraaten/Reports_DB_ERD

### Script Builder Setup
Opens **Build Setup** window.

Use this to configure script generation options and build types. The top of the window has a sample-table selector; choose a table to see how table- and column-based tokens resolve in each option's preview. The left side lists available script parameters, and the tabs hold individual Build Options. Use **Add Build Option** to add a tab, **Import From Another Project** to load options from an `.estp` setup, and **Save** to save the setup. Closing the window also applies the current options.

### Run Script Builder
Runs configured build scripts against current canvases and writes the generated files to each option's output directory. If **Override File If Exists** is off, a file with the same path is skipped; when on, it is replaced.

### Build tools and controls
- **BuildSetup**: main script builder setup, including the sample-table selector, parameter list, and Build Option tabs.
- **BuildOption**: one named option's output settings, Build Types, and read-only live sample output. The preview refreshes when the selected sample table or option/build-type settings change; it shows the expanded script text, not a file being written.
- **BuildTypeControl**: one Build Type's collapse/expand header, **Repeat** selector, and editable **Code** area.

### Script Builder fields (`BuildSetup` / `BuildOption` / `BuildTypeControl`)
#### Option setup fields
- **Build Option tab name**: Label used to identify this option in Build Setup.
- **File Name**: Name template for generated files. For **Foreach Canvas in Project**, `[[CanvasName]]` is replaced in the file name; for **Foreach Table in Project**, `[[CanvasName]]` and `[[TableName]]` are replaced. **Single File for Project** uses the file name as entered.
- **Output Directory**: Folder for generated files; use the **Search** button to choose a folder. The same canvas/table substitutions apply for the two repeating options; **Single File for Project** uses the directory as entered.
- **Repeat Option**: Chooses how many output files this option creates:
    - **Foreach Canvas in Project**: One file for each canvas. The file name and output directory can use `[[CanvasName]]`. Tables included in that canvas's build context are available to the script.
    - **Foreach Table in Project**: One file for each table across all canvases. The file name and output directory can use `[[CanvasName]]` and `[[TableName]]` to distinguish outputs.
    - **Single File for Project**: One file for the project. Use Build Type repeat selections such as **Foreach Table in Project** when the single file should contain generated content for multiple tables.
- **Override File If Exists**: Off skips an output file if it already exists; on replaces it.
- **Language Option**: Selects the language-specific value returned by `[[DataType]]`. The current selection available is **C#**.

#### Build Type fields
- **Add Build Type**: Adds a block with a name you enter. Its header shows the corresponding numbered slot, such as `[[0]]` or `[[1]]`.
- **Build Type Name**: Identifies the block in its header; the number in that header is the slot used in template code.
- **Repeat**: Chooses how often the block's **Code** runs in its current context. The first Build Type is the root template; its code runs once, and its Repeat selection does not control the root. Later Build Types are expanded into the matching numbered slot in the root/preceding code. The choices mean:
    - **Once**: Runs once in the current context.
    - **Foreach Table in Canvas**: Runs once for every table on the current canvas.
    - **Foreach Column in Table**: Runs once for every column in the current table.
    - **Foreach Primary Key in Table (Include Foreign Keys)**: Runs for each primary-key column, including a column that is also a foreign key.
    - **Foreach Primary Key in Table (Exclude Foreign Keys)**: Runs for each primary-key column that is not a foreign key.
    - **Foreach Foreign Key in Table (Exclude Primary Keys)**: Runs for each foreign-key column that is not part of the primary key.
    - **Foreach Foreign Key in Table (Include Primary Keys)**: Runs for every foreign-key column, including those that are also primary-key columns.
    - **Foreach Non-Key Column in Table**: Runs for each column that is neither a primary key nor a foreign key.
    - **Foreach Referenced Table**: For the current table, runs once for each distinct table in the project that has a foreign key pointing to it.
    - **Foreach Parent Table**: Runs once for each foreign-key constraint on the current table, with that constraint's referenced (parent) table as the foreign-table context. Composite foreign keys are handled as one constraint.
    - **Foreach Referenced Column in Parent Table**: Iterates the columns participating in the foreign-key relationship. When nested under **Foreach Parent Table**, it runs for each current-table foreign-key column in that constraint; otherwise it runs for each referenced column in the parent table.
    - **Foreach Table in Project**: Runs once for every table across all project canvases.
    - **Foreach Index in Table**: Runs once for each column in the current table marked as indexed.
- **Code**: Template text for this block. Use a numbered slot (for example, `[[1]]`) in another block to insert the expanded output here. Token values depend on the block's Repeat context and the selected sample table.

### Script Builder Deep Dive

#### How it works
1. Add one or more **Build Options** (tabs), then set each option's output name, directory, and **Repeat Option**.
2. Add **Build Types** and enter template text in each **Code** area.
3. The first Build Type is the root template: its code forms the output body. Its header may show `[[0]]`, but that slot is not expanded as a child block. Each later Build Type has a numbered slot, such as `[[1]]` or `[[2]]`; put that slot in the root or another block where its expanded text should appear.
4. Choose a **Repeat** selection for each later block to control which canvas, table, column, key, relationship, or index supplies values to that block. Nested block repeats run in the context established by the containing repeat.
5. Use the sample-table selector and read-only preview to check the expanded result. The preview is generated text for the current preview context; it does not write a file or guarantee that the result compiles. If no Build Types have been added, the preview is empty.
6. Run Script Builder to write output files according to each option's **Repeat Option** and path templates. The engine expands the templates and writes text; the user/team defines the code structure, naming conventions, and intended use.

#### Key placeholder tokens (supported by engine)
- `[[CanvasName]]`: Current canvas/tab name.
- `[[TableName]]`, `[[TableFriendlyName]]`, `[[TablePluralName]]`, `[[TableDescription]]`: Current table's name, friendly name, plural name, and description.
- `[[IndexColumnCount]]`: Number of columns in the current table marked as indexed.
- `[[ColumnName]]`, `[[ColumnFriendlyName]]`, `[[ColumnDescription]]`: Current column's name, friendly name, and description. These values depend on the selected Repeat context.
- `[[PrimaryKey]]`: Current column name only when it is a primary-key column; otherwise empty.
- `[[ForeignKey]]`: Current column name only when it is a foreign-key column; otherwise empty.
- `[[NoKeyColumn]]`: Current column name only when it is neither primary key nor foreign key; otherwise empty.
- `[[ParentTableName]]`, `[[ParentTableFriendlyName]]`, `[[ParentTablePluralName]]`, `[[ParentTableDescription]]`: Aliases for the matching foreign-table values below.
- `[[ForeignTableName]]`, `[[ForeignTableFriendlyName]]`, `[[ForeignTablePluralName]]`, `[[ForeignTableDescription]]`: Name, friendly name, plural name, and description of the current referenced/related table; empty when the block has no foreign-table context.
- `[[ForeignKeyConstraintName]]`: Current foreign-key constraint name; empty when no constraint is in context.
- `[[DataType]]`: Current column's type mapped for the selected **Language Option** (currently C#).
- `[[DatabaseColumnType]]`: Database type for the current column.
- `[[DatabaseColumnLength]]`: Current column's database field length.
- `[[DatabaseNullableType]]`: `NULL` or `NOT NULL` according to the current column's nullable setting.
- `[[DatabaseColumnTypeIDENTITY]]`: `true` when the current column's type ends in `IDENTITY`; otherwise `false` (or `false` when there is no current column).

#### Advanced template behavior
- **Nested block injection**: Place a later Build Type's numbered slot, such as `[[1]]`, in the code where its expanded text should appear. A block runs only when its slot is present in the template; unused blocks are not automatically appended.
- **Conditional insertion**: `[[IF{{A==B then Text}}]]` includes `Text` when the two substituted values are equal; `[[IF{{A==B then Text When True else Text When False}}]]` uses the text after `else` when they differ. The comparison is equality, not a general-purpose expression.
- **Optional separator markers**: Put a marker such as `[[?, ]]` after each repeated item. The final marker is removed, and earlier matching markers become the text inside the marker, producing a list without a trailing separator (for example, comma and space separated output).

#### Example of what a configured script can produce
The supplied sample setup is an example of a user's configuration, not a default template or a required output format. It defines four options: a single project-wide Entity Framework context, and per-table entity, view-model, and mapping-extension files. Its context template loops through project tables and combines table, key, and foreign-key blocks to produce `DbSet` declarations and relationship configuration; its entity template also demonstrates emitting index metadata. The other per-table templates use different column repeats to produce entity properties, view-model properties and assignments, navigation properties, and mapping code.

The sample outputs show the range of text a setup can generate, but the names, file layout, target framework, code conventions, selected repeats, and generated content all come from that setup and the project's ERD metadata. Another project or team can configure entirely different files and code. Treat sample output as an illustration to adapt and review, not as a guarantee that generated code is complete, idiomatic, or ready to compile.

#### Recommended workflow for teams
1. Start with one “golden” `.estp` setup.
2. Create options for the outputs your project needs (for example, entity classes, a context, view models, UI, SQL script , or mapping code).
3. Use clear naming conventions in `OutputFileName` and `OutputDirectory`.
4. Keep `Override File If Exists` off by default; enable only where safe.
5. Review generated outputs against your project's conventions and version control the setup and outputs as appropriate.

---

## Report Builder

### Setup
Opens **Report System Setup** control in a dialog.

Use this to configure report storage and data source options.

### Reports
Opens **Report Selector** control.

Use this to work with report categories and page sections.

### Reporting tools and controls
- **ReportSystemSetup**: report backend/config setup.
- **ReportSelector**: report pages/categories tabs.

### Report System Setup fields (`ReportSystemSetup`)
- **Database Type**: Storage backend (SQLite / MsSql / Postgres).
- **DB File Location**: Required for SQLite mode.
- **Database Setup fields** (if MsSql/Postgres): server/port/db/user/password/SSL/trusted as applicable.

### Report Designer main fields (`ReportDesigner` -> Report model)
- **Name**: Report name.
- **Description**: High-level report description.
- **Report Type**: Cover/Header-Footer/Final/Data (read-only context).
- **Report Version**: XML design version to save/edit.
- **Is Active Version**: Marks default active version.
- **Paper Kind**: Paper size.
- **Page Orientation**: Portrait/Landscape.
- **Production Connection**: Runtime database connection for data reports.
- **Page Left/Right/Top/Bottom Margin**: Print layout margins.

### Report Builder & Designer Deep Dive
Report Builder is a full report-definition environment with categories, versions, print setup, and visual section design.

#### Report Builder structure
- **Setup (Report System Setup)**: configure where report metadata is stored.
- **Reports (Report Selector)**:
    - **Data Report** tab
    - **Cover Pages** tab
    - **Headers and Footers** tab
    - **Final Pages** tab

#### Category management (Data Report)
- Add/Delete hierarchical categories.
- Select category to filter/manage report list.

#### Report listing and versioning
- Grid shows Report ID, Name, XML Version.
- Description preview panel.
- Edit existing reports.
- Save multiple versions and mark active version.

#### Report Designer capabilities
- Left panel: Save, Preview, Export PDF, Help actions.
- Metadata editor: name/type/version/margins.
- Toolbox items: Label, Border, Current Date, Image, Horizontal Line, Vertical Line, Page Break, Report Sum.
- Canvas/sections: multi-section layout with rulers and collapsible sections.
- Right properties panel: selected object properties, replace rules, where-link builder, SQL preview.
- Data report support: data source selector and table/column mapping tools.

---

## Help And About

### About
Opens **About** panel in a dialog.

Shows product information and a link to the GitHub repository.

### Reference Document
Opens this user manual from the embedded application resource.

### Help-related controls
- **About**: product info and GitHub link.
- **ReleaseNotes**: placeholder control exists in project; menu entry is currently disabled in the main menu.

---

## 3) Workspace Editing Areas

## Left Panel - Tools Stack
When a project is active, the tool stack normally contains:

- **Table tool** (`TableMenuItem` with a "new table" model)
- **Database Relation tool** (`RelationMenuItem`) if allowed by project settings
- **Virtual Relation tool** (`RelationMenuItem`) if allowed by project settings

### How tools work
- Drag **Table** into a canvas to create/add a table.
- Drag **Relation** into a canvas to start relation definition.

## Left Panel - Database Tables List
Area title: **Database Tables**

Features:
- Search box (**Search Tables**) filters table list by name.
- Each item is a **TableMenuItem**:
    - Left text: table name
    - Right text: canvas location/segment marker
    - Double-click: jump to that table in its canvas tab
    - Drag support (if table is not already bound to fixed location)

## Workspace Tabs (Canvas Area)
Each tab is a **TableCanvas** for one ERD segment.

Top toolbar in each canvas tab:
- **Reference Tables / Include in Context Build**
    - Opens **Selected Tables** window
    - Choose extra reference tables used in script build context
- **Print Canvas**
    - Opens print dialog and prints visual canvas
- **Edit Canvas Metadata**
    - Opens modal dialog **Edit Canvas**
    - Used for metadata such as table prefix
- **Metadata Labels**
    - Current prefix information
    - Lock status message

Main drawing surface:
- Pan/zoom enabled visual canvas (`TableWorkingCanvas` in pannable scroll viewer)
- Drag tables/relations onto canvas
- Move table objects visually

---

## 4) Table and Relation Editing

## Table Object UI (inside a canvas)
Each table shown on canvas is a **TableObject** control.

Visible content:
- Table title
- Columns grid (PK, FK, Column Name, Data Type, Allow Null)
- Indexed column highlight (Column Name and Data Type text shown in **Firebrick**)
- Add button for column creation

### Table header context menu
Right-click table title to access:

- **Edit Table Header**
    - Opens modal dialog **Edit Table Properties**
- **View Data**
    - Opens **Browse Data** window for selected connection
    - If multiple connections exist, choose a connection from a submenu
- **Export Data**
    - Opens **Export Manager** window
    - If multiple connections exist, choose a connection from a submenu
- **View Database Script**
    - Generates table create/foreign key script file and opens it
- **View Generated Script** (when build setup exists)
    - Script all / selected build option script preview file generation
- **Undo Changes**
    - Restores tracked modified values
- **Remove from Canvas**
    - Removes table visual from the current canvas
- **Drop Table**
    - Marks table for deletion in next forward engineering cycle

### Column grid context menu
Right-click columns area to access:

- **Column Usage**
    - Opens **Browse Data** with usage query
- **Add Column**
    - Opens **Column Edit** window
- **Edit Column**
    - Opens **Column Edit** window for selected column
- **Index Column** / **Remove Index Column**
    - Toggles indexing for the selected column
    - Disabled/hidden for non-indexable data types
    - Disabled for primary key columns (PK is already indexed by key design)
- **Delete Column**
    - Marks selected column as deleted for next build/apply cycle

### Table and column edit fields
#### Table Edit (`TableEdit` / Edit Table Properties)
- **Name**: Physical table name.
- **Schema**: Database schema (default often `dbo`).
- **Friendly Name**: Display/business name.
- **Plural Name**: Useful for generated code/UI labels.
- **Description**: Free text documentation.

#### Column Edit (`ColumnsEdit`)
- **Column Name**: Physical column name (can use system suggestions).
- **Friendly Name**: Human-readable label.
- **Data Type**: SQL type and length/precision format.
- **In Primary Key**: Marks column as part of PK.
- **Allow Nulls**: Nullable toggle.
- **Description**: Column documentation.

Notes:
- PK columns may lock some fields (name/key/null behavior).
- Data type can include forms like `varchar(255)`, `decimal(18,6)`, `int IDENTITY`.
- Indexing notes:
    - Index state is tracked per column (`IsIndexed` / `IndexName`).
    - DB reverse engineering reads index metadata for SQL Server and Postgres.
    - Forward engineering creates/drops non-PK column indexes based on model state.

## Relation Editing Flow
Dragging a relation tool to a canvas opens **Relation Editor** window.

In Relation Editor:
- Select parent table and child table
- Select participating columns
- Confirm to create/update relation mapping

The relation is then drawn on the canvas.

Relation visual behavior:
- Hover over relation to view the relation meta data
- Line style and color:
    - **Database Relation**: solid line in light steel blue
    - **Virtual Relation**: solid line in light green (diagram-only relation, not scripted to DB)
    - **Not enforced/optional child FK**: shown by an optional marker (small open circle) on the child end, not by a dotted line
- Endpoint notation:
    - Parent side shows a **one** marker (short bar)
    - Child side shows **one** marker for one-to-one style links
    - Child side shows **crow's-foot** marker for many-side links
- Hover and click behavior:
    - On mouse enter, relation line turns **orange** for tracking
    - On mouse leave, relation returns to its normal color unless selected
    - Left-click toggles selection color between **red** (selected) and default relation color
- Right Click provides a context menu to Edit or Delete a relation. (Remember to save the ERD after changes)

### Relation style examples (visual guide)

Text samples below are simplified examples of how relation endpoints are drawn:

| Relation intent | Sample drawing |
|---|---|
| One-to-one (required) | `TableA —\|────────\|— TableB` |
| One-to-many | `TableA —\|────────<— TableB` |
| Optional one-to-one | `TableA —\|────────o\|— TableB` |
| Optional one-to-many | `TableA —\|────────o<— TableB` |
| Virtual relation (diagram-only) | `TableA —\|────────<— TableB` (same solid style, light green color) |

Legend:
- `|` = one
- `<` = many (crow's-foot side)
- `o` = optional (nullable child side)

---

## 5) Status, Locking, and Quick Start

## Status and Locking Behavior (User Visible)
- Canvas edits can trigger lock indicators to avoid conflicting updates.
- Bottom status displays branch/connection and runtime messages.
- Conflict workflows can require manual merge acceptance before continuing.

## Practical Quick Start
1. **File -> New Project** (or Open Project).
2. Add a canvas via **Project -> Add Project Canvas**.
3. Load database tables via **Database -> Get DB Tables**.
4. Drag tables from left list into canvas tabs.
5. Edit tables/columns/relations from canvas context menus.
6. Save via **File -> Save Project**.
7. Compare/apply DB changes with **Database** menu.
8. Configure/generate scripts with **Build** menu.
9. Use **Git** menu for collaboration workflows.
