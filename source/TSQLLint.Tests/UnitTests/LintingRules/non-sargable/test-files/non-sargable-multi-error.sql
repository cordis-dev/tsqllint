SELECT * FROM Foo INNER JOIN Bar ON UPPER(Foo.name) = 'FOO';
SELECT * FROM Foo WHERE UPPER(Foo.name) = 'FOO';
SELECT Name FROM Foo WHERE LEFT(Foo.Name, 1) = 'A';
SELECT * FROM Foo WHERE CONVERT(CHAR(10), CreatedDate, 121) = '2017-08-19';
SELECT * FROM Foo WHERE DATEDIFF(millisecond, Foo.CreatedDate, GETDATE()) > 1000;
SELECT Name FROM Foo WHERE CAST(Foo.CreatedDateString AS datetime) > GETDATE();
SELECT Name FROM Foo WHERE YEAR(Foo.Created) = 2024 AND Foo.Active = 1;
SELECT Name FROM Foo WHERE 'A' = LTRIM(RTRIM(Foo.Name));
SELECT Name FROM Foo WHERE ISNULL(Foo.ID, 0) = 0;
SELECT Name FROM Foo WHERE COALESCE(Foo.ID, 0) IN (1, 2);
SELECT Name FROM Foo WHERE SUBSTRING(Foo.Name, 1, 2) LIKE 'AB';
SELECT Name FROM Foo WHERE DATEADD(DAY, 1, Foo.Created) BETWEEN '2024-01-01' AND '2024-02-01';
UPDATE Foo SET Name = 'A' WHERE UPPER(Name) = 'B';
DELETE FROM Foo WHERE LOWER(Name) = 'b';
SELECT Name FROM Production.Product WHERE ProductSubcategoryID IN (SELECT ProductSubcategoryID FROM Production.ProductSubcategory WHERE UPPER(Foo.name) = 'Foo');
SELECT f.Name FROM Foo f JOIN Bar b ON b.ID = f.ID WHERE FLOOR(f.Price) = 3;
SELECT Name FROM Foo
	WHERE UPPER(Foo.name) = 'Foo';
