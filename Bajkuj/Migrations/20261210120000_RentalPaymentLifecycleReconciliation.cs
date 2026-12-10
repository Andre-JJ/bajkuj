using Bajkuj.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Bajkuj.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261210120000_RentalPaymentLifecycleReconciliation")]
public sealed class RentalPaymentLifecycleReconciliation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE `Zmluvy` AS z
            INNER JOIN `Prenajmy` AS r ON r.`Id` = z.`PrenajomId`
            SET z.`Stav` = CASE
                WHEN z.`Stav` = 'Čaká na schválenie' OR
                     (z.`Stav` IS NULL AND r.`Stav` = 'CAKA') THEN 'Čaká na schválenie'
                WHEN z.`Stav` IN ('Schválená', 'Schválené') OR
                     (z.`Stav` IS NULL AND r.`Stav` = 'PRENAJATY') THEN 'Schválené'
                WHEN z.`Stav` IN ('Zamietnutá', 'Zamietnuté') OR
                     (z.`Stav` IS NULL AND r.`Stav` = 'ZAMIETNUTY') THEN 'Zamietnuté'
            END
            WHERE z.`Stav` IN ('Čaká na schválenie', 'Schválená', 'Schválené', 'Zamietnutá', 'Zamietnuté')
               OR (z.`Stav` IS NULL AND r.`Stav` IN ('CAKA', 'PRENAJATY', 'ZAMIETNUTY'));
            """);

        migrationBuilder.Sql("""
            INSERT INTO `Platby` (`PrenajomId`, `Suma`, `Stav`)
            SELECT r.`Id`, b.`CenaRocne`, CASE z.`Stav`
                WHEN 'Čaká na schválenie' THEN 'Čaká na úhradu'
                WHEN 'Schválené' THEN 'Uhradené'
                WHEN 'Zamietnuté' THEN 'Neuhradené'
            END
            FROM `Zmluvy` AS z
            INNER JOIN `Prenajmy` AS r ON r.`Id` = z.`PrenajomId`
            INNER JOIN `Bicykle` AS b ON b.`Id` = r.`BicykelId`
            WHERE z.`Stav` IN ('Čaká na schválenie', 'Schválené', 'Zamietnuté')
              AND NOT EXISTS (
                  SELECT 1 FROM `Platby` AS existing
                  WHERE existing.`PrenajomId` = r.`Id`
              );
            """);

        migrationBuilder.Sql("""
            UPDATE `Platby` AS p
            INNER JOIN `Prenajmy` AS r ON r.`Id` = p.`PrenajomId`
            INNER JOIN `Zmluvy` AS z ON z.`PrenajomId` = r.`Id`
            INNER JOIN `Bicykle` AS b ON b.`Id` = r.`BicykelId`
            SET p.`Suma` = b.`CenaRocne`,
                p.`Stav` = CASE z.`Stav`
                    WHEN 'Čaká na schválenie' THEN 'Čaká na úhradu'
                    WHEN 'Schválené' THEN 'Uhradené'
                    WHEN 'Zamietnuté' THEN 'Neuhradené'
                END
            WHERE z.`Stav` IN ('Čaká na schválenie', 'Schválené', 'Zamietnuté');
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // This data correction is intentionally not reversed to preserve payment history.
    }
}
