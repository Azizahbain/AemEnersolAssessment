WITH RankedWells AS (
    SELECT
        w.Id,
        w.PlatformId,
        w.UniqueName,
        w.Latitude,
        w.Longitude,
        w.CreatedAt,
        w.UpdatedAt,
        ROW_NUMBER() OVER (
            PARTITION BY w.PlatformId
            ORDER BY w.UpdatedAt DESC, w.Id DESC
        ) AS RowNum
    FROM [Well] w
)
SELECT
    p.PlatformName,
    rw.Id,
    rw.PlatformId,
    rw.UniqueName,
    rw.Latitude,
    rw.Longitude,
    rw.CreatedAt,
    rw.UpdatedAt
FROM RankedWells rw
INNER JOIN [Platform] p
    ON p.Id = rw.PlatformId
WHERE rw.RowNum = 1
ORDER BY p.Id;
