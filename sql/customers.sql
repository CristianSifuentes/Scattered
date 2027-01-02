
select * from musa_customers.dbo.CustomerTypes;
SELECT * FROM  musa_customers.dbo.Customers as customers order by customers.CustomerId desc;

--La idea de la copia sí viene de Distribt. Allí, Pedidos guarda los nombres de los productos en su propia colección de MongoDB, ProductName, para no depender siempre del servicio de Productos. Musa aplicó lo mismo en SQL Server, con clientes, sucursales, empleados, productos y países.
-- las tablas copy 
-- Sí, tienen la misma intención: guardar una copia pequeña de un dato ajeno, actualizada por avisos de RabbitMQ, para no consultar al otro servicio cada vez.
-- que hace?
select * from musa_customers.dbo.Inbox;
select * from musa_customers.dbo.Outbox;

select * from musa_customers.dbo.CountriesCopy;


-- musca_catalog
select * from musa_catalog.dbo.Categories;
select * from musa_catalog.dbo.Products;

select * from musa_catalog.[dbo].[StockAdjustments]

