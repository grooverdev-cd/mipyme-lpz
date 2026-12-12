-- SIS-0321 · MiPymes · Inventario y reposición
-- PostgreSQL 18.7-trixie · uuidv7() es función nativa del core (sin extensiones)
-- Se ejecuta solo al inicializar un volumen nuevo.

CREATE TABLE productos (
    id      UUID PRIMARY KEY DEFAULT uuidv7(),
    nombre  TEXT NOT NULL UNIQUE,
    unidad  TEXT NOT NULL DEFAULT 'u',
    minimo  INTEGER CHECK (minimo >= 0)          -- NULL permitido => RN-05
);

CREATE TABLE movimientos (
    id          UUID PRIMARY KEY DEFAULT uuidv7(),
    producto_id UUID NOT NULL REFERENCES productos(id) ON DELETE RESTRICT,
    tipo        TEXT NOT NULL CHECK (tipo IN ('entrada','salida')),
    cantidad    INTEGER NOT NULL CHECK (cantidad > 0),   -- RN-03
    fecha       DATE NOT NULL DEFAULT current_date,
    creado_en   TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX ix_movimientos_producto ON movimientos (producto_id);

-- RN-01: NO existe columna de saldo. La existencia se deriva de los eventos.
-- ON DELETE RESTRICT: el historial es auditable; borrar un maestro con
-- movimientos se rechaza (responde a la "pérdida de datos" del problema de contexto).

-- ============ SEMILLA: los tres casos borde ============
INSERT INTO productos (id, nombre, unidad, minimo) VALUES
    ('01a22ee6-b000-7001-8000-000000000001', 'Arroz',  'u',   10),  -- igualdad transitoria
    ('01a22ee6-b000-7001-8000-000000000002', 'Aceite', 'u',    5),  -- igualdad permanente (RN-04)
    ('01a22ee6-b000-7001-8000-000000000003', 'Harina', 'u', NULL);  -- sin umbral (RN-05)

INSERT INTO movimientos (id, producto_id, tipo, cantidad, fecha) VALUES
    ('01a22ee6-b000-7002-8000-000000000001','01a22ee6-b000-7001-8000-000000000001','entrada',10,'2026-12-01'),
    ('01a22ee6-b000-7002-8000-000000000002','01a22ee6-b000-7001-8000-000000000002','entrada', 5,'2026-12-01'),
    ('01a22ee6-b000-7002-8000-000000000003','01a22ee6-b000-7001-8000-000000000003','entrada', 4,'2026-12-01');

-- ============ Vistas: evidencia auditable de RN-01, RN-04 y RN-05 ============
CREATE VIEW v_existencias AS
SELECT p.id,
       p.nombre,
       p.minimo,
       COALESCE(SUM(CASE WHEN m.tipo = 'entrada' THEN m.cantidad ELSE 0 END), 0) AS entradas,
       COALESCE(SUM(CASE WHEN m.tipo = 'salida'  THEN m.cantidad ELSE 0 END), 0) AS salidas,
       COALESCE(SUM(CASE WHEN m.tipo = 'entrada' THEN m.cantidad ELSE -m.cantidad END), 0) AS saldo
FROM productos p
LEFT JOIN movimientos m ON m.producto_id = p.id     -- LEFT JOIN + COALESCE:
GROUP BY p.id, p.nombre, p.minimo;                  -- sin movimientos => 0, no error

CREATE VIEW v_alertas_reposicion AS
SELECT id, nombre, minimo, saldo, (minimo - saldo) AS brecha
FROM v_existencias
WHERE minimo IS NOT NULL      -- RN-05
  AND saldo < minimo          -- RN-04: ESTRICTO. Nunca <=
ORDER BY brecha DESC, id;