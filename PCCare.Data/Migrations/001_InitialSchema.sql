-- ============================================================
-- PC CARE MANAGER
-- Base de datos SQLite
-- Esquema inicial: versión 1
-- ============================================================

-- ============================================================
-- 1. COMPUTERS
-- ============================================================

CREATE TABLE IF NOT EXISTS Computers
(
    ComputerId INTEGER PRIMARY KEY AUTOINCREMENT,
    MachineId TEXT NOT NULL UNIQUE,
    ComputerName TEXT NOT NULL,
    FirstSeenUtc TEXT NOT NULL,
    LastSeenUtc TEXT NOT NULL
);

-- ============================================================
-- 2. INVENTORIES
-- ============================================================

CREATE TABLE IF NOT EXISTS Inventories
(
    InventoryId INTEGER PRIMARY KEY AUTOINCREMENT,
    ComputerId INTEGER NOT NULL,
    ScanDateUtc TEXT NOT NULL,
    Status TEXT NOT NULL DEFAULT 'Completed'
        CHECK (Status IN ('Completed', 'Partial', 'Failed')),
    ComponentCount INTEGER NOT NULL DEFAULT 0
        CHECK (ComponentCount >= 0),
    ErrorCount INTEGER NOT NULL DEFAULT 0
        CHECK (ErrorCount >= 0),
    FOREIGN KEY (ComputerId)
        REFERENCES Computers(ComputerId)
        ON DELETE CASCADE
);

-- ============================================================
-- 3. COMPONENTS
-- ============================================================

CREATE TABLE IF NOT EXISTS Components
(
    ComponentId INTEGER PRIMARY KEY AUTOINCREMENT,
    InventoryId INTEGER NOT NULL,
    Category TEXT NOT NULL,
    ComponentName TEXT NOT NULL,
    HardwareId TEXT,
    ComponentKey TEXT,
    FOREIGN KEY (InventoryId)
        REFERENCES Inventories(InventoryId)
        ON DELETE CASCADE
);

-- ============================================================
-- 4. COMPONENT PROPERTIES
-- ============================================================

CREATE TABLE IF NOT EXISTS ComponentProperties
(
    PropertyId INTEGER PRIMARY KEY AUTOINCREMENT,
    ComponentId INTEGER NOT NULL,
    PropertyName TEXT NOT NULL,
    PropertyValue TEXT,
    RawValue TEXT,
    ValueType TEXT,
    FOREIGN KEY (ComponentId)
        REFERENCES Components(ComponentId)
        ON DELETE CASCADE
);

-- ============================================================
-- 5. INVENTORY CHANGES
-- ============================================================

CREATE TABLE IF NOT EXISTS InventoryChanges
(
    ChangeId INTEGER PRIMARY KEY AUTOINCREMENT,
    InventoryId INTEGER NOT NULL,
    PreviousInventoryId INTEGER,
    ChangeType TEXT NOT NULL
        CHECK (
            ChangeType IN
            (
                'Added',
                'Removed',
                'Modified'
            )
        ),
    ComponentKey TEXT,
    PropertyName TEXT,
    PreviousValue TEXT,
    CurrentValue TEXT,
    FOREIGN KEY (InventoryId)
        REFERENCES Inventories(InventoryId)
        ON DELETE CASCADE,
    FOREIGN KEY (PreviousInventoryId)
        REFERENCES Inventories(InventoryId)
        ON DELETE SET NULL
);

-- ============================================================
-- ÍNDICES
-- ============================================================

CREATE INDEX IF NOT EXISTS IX_Inventories_Computer_Date
ON Inventories(ComputerId, ScanDateUtc DESC);

CREATE INDEX IF NOT EXISTS IX_Components_Inventory
ON Components(InventoryId);

CREATE INDEX IF NOT EXISTS IX_Components_Category
ON Components(InventoryId, Category);

CREATE INDEX IF NOT EXISTS IX_Components_ComponentKey
ON Components(InventoryId, ComponentKey);

CREATE INDEX IF NOT EXISTS IX_Properties_Component
ON ComponentProperties(ComponentId);

CREATE INDEX IF NOT EXISTS IX_Changes_Inventory
ON InventoryChanges(InventoryId);

-- ============================================================
-- VERSIÓN DEL ESQUEMA
-- ============================================================

PRAGMA user_version = 1;
