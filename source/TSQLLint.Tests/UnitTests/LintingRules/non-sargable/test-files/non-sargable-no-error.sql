
SELECT ISNULL(Name, 0) FROM Foo;

SELECT * FROM Foo WHERE Foo.name = UPPER('foo');

SELECT * FROM Foo WHERE UPPER('foo') = Foo.name;

SELECT * FROM Foo WHERE Foo.Value >= DATEADD(DAY, -3, GETDATE());

SELECT * FROM Foo WHERE Foo.Value >= datediff(HOUR, GETUTCDATE(), GETDATE());

SELECT Name
FROM Production.Product
WHERE ProductSubcategoryID IN
    (SELECT ProductSubcategoryID
     FROM Production.ProductSubcategory
     WHERE UPPER('foo') = Foo.name);

SELECT Name
FROM Production.Product
WHERE ProductSubcategoryID IN
    (SELECT ProductSubcategoryID
     FROM Production.ProductSubcategory
     WHERE Foo.Value >= DATEADD(DAY, -3, GETDATE()));

SELECT Name
FROM Production.Product
WHERE ProductSubcategoryID IN
    (SELECT ProductSubcategoryID
     FROM Production.ProductSubcategory
     WHERE Foo.Value >= datediff(HOUR, GETUTCDATE(), GETDATE()));

-- no errors with isnull and an additional where clause (that could hit index)
SELECT Name FROM Foo 
WHERE Foo.Value = 'Active'
AND ISNULL(ID, 0) != 0

SELECT Name FROM Foo 
WHERE ISNULL(ID, 0) != 0
AND Foo.Value = 'Active'

SELECT Name FROM Foo 
WHERE ISNULL(ID, 0) != 0
AND Foo.Value like '%active%'

SELECT Name FROM Foo 
WHERE ISNULL(ID, 0) != 0
AND Foo.Value BETWEEN 1 AND 100;

SELECT Name FROM Foo 
WHERE ISNULL(ID, 0) != 0
AND Foo.Value IN (1, 2, 3, 4, 5)

SELECT Name FROM Foo 
WHERE ISNULL(ID, 0) != 0
AND Foo.Value > 100;

SELECT Name FROM Foo 
INNER JOIN BAR ON ISNULL(Foo.ID, 0) = BAR.ID
AND Foo.Value > 100;

SELECT Name FROM Foo WHERE UPPER(Foo.Name) <> 'A';
SELECT Name FROM Foo WHERE UPPER(Foo.Name) NOT LIKE 'A%';
SELECT Name FROM Foo WHERE NOT (UPPER(Foo.Name) = 'A');
SELECT Name FROM Foo WHERE UPPER(Foo.Name) = UPPER(Foo.Other);
SELECT Name FROM Foo WHERE CAST(Foo.Created AS DATE) = '2024-01-01';
SELECT Name FROM Foo WHERE ISNUMERIC(Foo.Value) = 1;
SELECT Name FROM Foo WHERE MyFunction(Foo.Value) = 1;
SELECT Name FROM Foo WHERE dbo.MyFunction(Foo.Value) = 1;
SELECT Name FROM Foo WHERE RIGHT(Foo.Name, 1) = 'A';
SELECT Name FROM Foo WHERE SUBSTRING(Foo.Name, 2, 1) = 'A';
SELECT Name FROM Foo WHERE ISNULL(Foo.A, Foo.B) = 1;
SELECT name FROM sys.objects WHERE OBJECTPROPERTY(object_id, N'IsTable') = 1 AND UPPER(name) = 'FOO';
SELECT i.ID FROM inserted i WHERE UPPER(i.Name) = 'FOO';
SELECT s.value FROM STRING_SPLIT(@list, ',') s WHERE LTRIM(s.value) = 'a';
SELECT Name FROM Foo WHERE YEAR(GETDATE()) = 2024;
SELECT Name FROM #Foo WHERE UPPER(Name) = 'A';
SELECT t.Name FROM @Foo t WHERE UPPER(t.Name) = 'A';
UPDATE @Foo SET Name = 'A' WHERE UPPER(Name) = 'B';
