-- Chạy bằng psql -v ON_ERROR_STOP=1 -f reports/verify.sql trên database QTKD.
SELECT c.conrelid::regclass AS "Table", c.contype AS "Type", c.conname,
       pg_get_constraintdef(c.oid) AS "Definition"
FROM pg_constraint c
JOIN pg_namespace n ON n.oid = c.connamespace
WHERE n.nspname = 'public'
  AND c.conrelid IN ('"Customers"'::regclass, '"Contracts"'::regclass,
                     '"PriceLists"'::regclass, '"PriceItems"'::regclass)
ORDER BY 1, 2, 3;

SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId";
SELECT "Id", "Name", "Status" FROM "Customers" ORDER BY "Id";
SELECT "Id", "ContractNo", "CustomerId", "StartDate", "EndDate", "Status", "SubmittedAt"
FROM "Contracts" ORDER BY "Id";
SELECT p."Id", p."Name", p."EffectiveDate", i."ServiceCode", i."UnitPrice"
FROM "PriceLists" p JOIN "PriceItems" i ON i."PriceListId" = p."Id"
ORDER BY p."Id", i."ServiceCode";
