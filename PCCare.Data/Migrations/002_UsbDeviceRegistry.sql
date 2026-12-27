-- ============================================================
-- SYSVITALS SUITE
-- Migración 002
-- Registro histórico de dispositivos USB
-- ============================================================

-- ============================================================
-- 1. REGISTRO DE DISPOSITIVOS USB
-- ============================================================

CREATE TABLE IF NOT EXISTS UsbDeviceRegistry
(
    UsbDeviceId INTEGER PRIMARY KEY AUTOINCREMENT,
    ComputerId INTEGER NOT NULL,
    InstanceId TEXT NOT NULL,
    ContainerId TEXT,
    VendorId TEXT NOT NULL,
    ProductId TEXT NOT NULL,
    DeviceName TEXT NOT NULL,
    Manufacturer TEXT,
    ParentInstanceId TEXT,
    IsHub INTEGER NOT NULL DEFAULT 0
        CHECK (IsHub IN (0, 1)),
    FirstSeenUtc TEXT NOT NULL,
    LastSeenUtc TEXT NOT NULL,
    LastConnectedUtc TEXT,
    LastDisconnectedUtc TEXT,
    LastScanUtc TEXT NOT NULL,
    IsPresent INTEGER NOT NULL DEFAULT 0
        CHECK (IsPresent IN (0, 1)),
    ConnectionCount INTEGER NOT NULL DEFAULT 0
        CHECK (ConnectionCount >= 0),
    KeepAlways INTEGER NOT NULL DEFAULT 0
        CHECK (KeepAlways IN (0, 1)),
    IgnoreWarnings INTEGER NOT NULL DEFAULT 0
        CHECK (IgnoreWarnings IN (0, 1)),
    Notes TEXT,
    FOREIGN KEY (ComputerId)
        REFERENCES Computers(ComputerId)
        ON DELETE CASCADE,
    UNIQUE (ComputerId, InstanceId)
);

-- ============================================================
-- 2. EVENTOS DE CONEXIÓN USB
-- ============================================================

CREATE TABLE IF NOT EXISTS UsbConnectionEvents
(
    EventId INTEGER PRIMARY KEY AUTOINCREMENT,
    UsbDeviceId INTEGER NOT NULL,
    EventType TEXT NOT NULL
        CHECK (
            EventType IN
            (
                'Connected',
                'Disconnected'
            )
        ),
    EventDateUtc TEXT NOT NULL,
    Source TEXT NOT NULL,
    Notes TEXT,
    FOREIGN KEY (UsbDeviceId)
        REFERENCES UsbDeviceRegistry(UsbDeviceId)
        ON DELETE CASCADE
);

-- ============================================================
-- 3. ÍNDICES
-- ============================================================

CREATE INDEX IF NOT EXISTS IX_UsbRegistry_Computer
ON UsbDeviceRegistry(ComputerId);

CREATE INDEX IF NOT EXISTS IX_UsbRegistry_LastSeen
ON UsbDeviceRegistry(ComputerId, LastSeenUtc DESC);

CREATE INDEX IF NOT EXISTS IX_UsbRegistry_Present
ON UsbDeviceRegistry(ComputerId, IsPresent);

CREATE INDEX IF NOT EXISTS IX_UsbRegistry_VidPid
ON UsbDeviceRegistry(VendorId, ProductId);

CREATE INDEX IF NOT EXISTS IX_UsbEvents_Device_Date
ON UsbConnectionEvents(UsbDeviceId, EventDateUtc DESC);

-- ============================================================
-- 4. VERSIÓN DEL ESQUEMA
-- ============================================================

PRAGMA user_version = 2;