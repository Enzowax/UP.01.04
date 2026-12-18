-- Microsoft SQL Server. Выполнить весь скрипт в SSMS.
USE master;
GO
IF DB_ID(N'ShoeStore') IS NULL
    EXEC(N'CREATE DATABASE [ShoeStore]');
GO
USE [ShoeStore];
GO
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.product') IS NULL
BEGIN
CREATE TABLE dbo.category (
    category_id int IDENTITY(1, 1) PRIMARY KEY,
    name nvarchar(100) NOT NULL UNIQUE
);

CREATE TABLE dbo.supplier (
    supplier_id int IDENTITY(1, 1) PRIMARY KEY,
    name nvarchar(100) NOT NULL UNIQUE
);

CREATE TABLE dbo.manufacturer (
    manufacturer_id int IDENTITY(1, 1) PRIMARY KEY,
    name nvarchar(100) NOT NULL UNIQUE
);

CREATE TABLE dbo.unit (
    unit_id int IDENTITY(1, 1) PRIMARY KEY,
    name nvarchar(100) NOT NULL UNIQUE
);

CREATE TABLE dbo.product (
    sku nvarchar(32) PRIMARY KEY,
    name nvarchar(100) NOT NULL,
    unit_id int NOT NULL REFERENCES dbo.unit (unit_id),
    price decimal(12, 2) NOT NULL CHECK (price >= 0),
    supplier_id int NOT NULL REFERENCES dbo.supplier (supplier_id),
    manufacturer_id int NOT NULL REFERENCES dbo.manufacturer (manufacturer_id),
    category_id int NOT NULL REFERENCES dbo.category (category_id),
    discount_pct decimal(5, 2) NOT NULL DEFAULT 0 CHECK (discount_pct BETWEEN 0 AND 100),
    size_from int NOT NULL CHECK (size_from > 0),
    size_to int NOT NULL,
    description nvarchar(500) NOT NULL,
    photo_path nvarchar(260),
    CONSTRAINT ck_product_size_range CHECK (size_to >= size_from)
);

CREATE TABLE dbo.product_stock (
    sku nvarchar(32) NOT NULL REFERENCES dbo.product (sku) ON DELETE CASCADE,
    shoe_size int NOT NULL CHECK (shoe_size > 0),
    quantity int NOT NULL CHECK (quantity >= 0),
    PRIMARY KEY (sku, shoe_size)
);

CREATE TABLE dbo.user_role (
    role_id int IDENTITY(1, 1) PRIMARY KEY,
    name nvarchar(100) NOT NULL UNIQUE
);

CREATE TABLE dbo.[user] (
    user_id int IDENTITY(1, 1) PRIMARY KEY,
    role_id int NOT NULL REFERENCES dbo.user_role (role_id),
    full_name nvarchar(200) NOT NULL,
    login nvarchar(256) NOT NULL UNIQUE,
    password_hash nvarchar(200) NOT NULL
);

CREATE TABLE dbo.pickup_point (
    pickup_point_id int IDENTITY(1, 1) PRIMARY KEY,
    address nvarchar(250) NOT NULL UNIQUE
);

CREATE TABLE dbo.order_status (
    status_id int IDENTITY(1, 1) PRIMARY KEY,
    name nvarchar(100) NOT NULL UNIQUE
);

CREATE TABLE dbo.customer_order (
    order_id int IDENTITY(1, 1) PRIMARY KEY,
    ordered_on date,
    delivery_on date NOT NULL,
    pickup_point_id int NOT NULL REFERENCES dbo.pickup_point (pickup_point_id),
    customer_id int NOT NULL REFERENCES dbo.[user] (user_id),
    pickup_code nvarchar(20) NOT NULL,
    status_id int NOT NULL REFERENCES dbo.order_status (status_id),
    CONSTRAINT ck_customer_order_dates CHECK (delivery_on >= ordered_on)
);

CREATE TABLE dbo.order_item (
    order_id int NOT NULL REFERENCES dbo.customer_order (order_id) ON DELETE CASCADE,
    sku nvarchar(32) NOT NULL REFERENCES dbo.product (sku),
    quantity int NOT NULL CHECK (quantity > 0),
    PRIMARY KEY (order_id, sku)
);

-- Заказ № 7: исходная дата 30.02.2025 недействительна, поэтому импортирована как NULL.
-- В открытой версии используются демонстрационные учётные записи.
-- Роли учетных записей сохранены по user_import.xlsx.
-- Исходные позиции заказа содержат артикул и количество без размера.


SET IDENTITY_INSERT dbo.[category] ON;

INSERT INTO dbo.[category] (category_id, name) VALUES
(1, N'Женская обувь'),
(2, N'Мужская обувь');
SET IDENTITY_INSERT dbo.[category] OFF;

SET IDENTITY_INSERT dbo.[supplier] ON;

INSERT INTO dbo.[supplier] (supplier_id, name) VALUES
(1, N'Kari'),
(2, N'Обувь для вас');
SET IDENTITY_INSERT dbo.[supplier] OFF;

SET IDENTITY_INSERT dbo.[manufacturer] ON;

INSERT INTO dbo.[manufacturer] (manufacturer_id, name) VALUES
(1, N'Kari'),
(2, N'Marco Tozzi'),
(3, N'Рос'),
(4, N'Rieker'),
(5, N'Alessio Nesca'),
(6, N'CROSBY');
SET IDENTITY_INSERT dbo.[manufacturer] OFF;

SET IDENTITY_INSERT dbo.[unit] ON;

INSERT INTO dbo.[unit] (unit_id, name) VALUES
(1, N'шт.');
SET IDENTITY_INSERT dbo.[unit] OFF;

INSERT INTO dbo.[product] (sku, name, unit_id, price, supplier_id, manufacturer_id, category_id, discount_pct, size_from, size_to, description, photo_path) VALUES
(N'B320R5', N'Туфли', 1, 4300.00, 1, 4, 1, 2.00, 36, 41, N'Туфли Rieker женские демисезонные, размер 41, цвет коричневый', N'images/9.jpg'),
(N'B431R5', N'Ботинки', 1, 2700.00, 2, 4, 2, 2.00, 40, 45, N'Мужские кожаные ботинки/мужские ботинки', NULL),
(N'C436G5', N'Ботинки', 1, 10200.00, 1, 5, 1, 15.00, 36, 41, N'Ботинки женские, ARGO, размер 40', NULL),
(N'D268G5', N'Туфли', 1, 4399.00, 2, 4, 1, 3.00, 36, 41, N'Туфли Rieker женские демисезонные, размер 36, цвет коричневый', NULL),
(N'D329H3', N'Полуботинки', 1, 1890.00, 2, 5, 1, 4.00, 36, 41, N'Полуботинки Alessio Nesca женские 3-30797-47, размер 37, цвет: бордовый', N'images/8.png'),
(N'D364R4', N'Туфли', 1, 12400.00, 1, 1, 1, 16.00, 36, 41, N'Туфли Luiza Belly женские Kate-lazo черные из натуральной замши', NULL),
(N'D572U8', N'Кроссовки', 1, 4100.00, 2, 3, 2, 3.00, 40, 45, N'129615-4 Кроссовки мужские', N'images/6.png'),
(N'E482R4', N'Полуботинки', 1, 1800.00, 1, 1, 1, 2.00, 36, 41, N'Полуботинки kari женские MYZ20S-149, размер 41, цвет: черный', NULL),
(N'F427R5', N'Ботинки', 1, 11800.00, 2, 4, 1, 15.00, 36, 41, N'Ботинки на молнии с декоративной пряжкой FRAU', NULL),
(N'F572H7', N'Туфли', 1, 2700.00, 1, 2, 1, 2.00, 36, 41, N'Туфли Marco Tozzi женские летние, размер 39, цвет черный', N'images/7.png'),
(N'F635R4', N'Ботинки', 1, 3244.00, 2, 2, 1, 2.00, 36, 41, N'Ботинки Marco Tozzi женские демисезонные, размер 39, цвет бежевый', N'images/2.png'),
(N'G432E4', N'Туфли', 1, 2800.00, 1, 1, 1, 3.00, 36, 41, N'Туфли kari женские TR-YR-413017, размер 37, цвет: черный', N'images/10.jpg'),
(N'G531F4', N'Ботинки', 1, 6600.00, 1, 1, 1, 12.00, 36, 41, N'Ботинки женские зимние ROMER арт. 893167-01 Черный', NULL),
(N'G783F5', N'Ботинки', 1, 5900.00, 1, 3, 2, 2.00, 40, 45, N'Мужские ботинки Рос-Обувь кожаные с натуральным мехом', N'images/4.png'),
(N'H535R5', N'Ботинки', 1, 2300.00, 2, 4, 1, 2.00, 36, 41, N'Женские Ботинки демисезонные', NULL),
(N'H782T5', N'Туфли', 1, 4499.00, 1, 1, 2, 4.00, 40, 45, N'Туфли kari мужские классика MYZ21AW-450A, размер 43, цвет: черный', N'images/3.png'),
(N'J384T6', N'Ботинки', 1, 3800.00, 2, 4, 2, 2.00, 40, 45, N'B3430/14 Полуботинки мужские Rieker', N'images/5.png'),
(N'J542F5', N'Тапочки', 1, 500.00, 1, 1, 2, 13.00, 40, 45, N'Тапочки мужские Арт.70701-55-67син р.41', NULL),
(N'K345R4', N'Полуботинки', 1, 2100.00, 2, 6, 2, 2.00, 40, 45, N'407700/01-02 Полуботинки мужские CROSBY', NULL),
(N'K358H6', N'Тапочки', 1, 599.00, 1, 4, 2, 20.00, 40, 45, N'Тапочки мужские син р.41', NULL),
(N'L754R4', N'Полуботинки', 1, 1700.00, 1, 1, 1, 2.00, 36, 41, N'Полуботинки kari женские WB2020SS-26, размер 38, цвет: черный', NULL),
(N'M542T5', N'Кроссовки', 1, 2800.00, 2, 4, 2, 18.00, 40, 45, N'Кроссовки мужские TOFA', NULL),
(N'N457T5', N'Полуботинки', 1, 4600.00, 1, 6, 1, 3.00, 36, 41, N'Полуботинки Ботинки черные зимние, мех', NULL),
(N'O754F4', N'Туфли', 1, 5400.00, 2, 4, 1, 4.00, 36, 41, N'Туфли женские демисезонные Rieker артикул 55073-68/37', NULL),
(N'P764G4', N'Туфли', 1, 6800.00, 1, 6, 1, 15.00, 36, 41, N'Туфли женские, ARGO, размер 38', N'images/11.png'),
(N'S213E3', N'Полуботинки', 1, 2156.00, 2, 6, 2, 3.00, 40, 45, N'407700/01-01 Полуботинки мужские CROSBY', NULL),
(N'S326R5', N'Тапочки', 1, 9900.00, 2, 6, 2, 17.00, 40, 45, N'Мужские кожаные тапочки "Профиль С.Дали"', NULL),
(N'S634B5', N'Кеды', 1, 5500.00, 2, 6, 2, 3.00, 40, 45, N'Кеды Caprice мужские демисезонные, размер 42, цвет черный', NULL),
(N'T324F5', N'Сапоги', 1, 4699.00, 1, 6, 1, 2.00, 36, 41, N'Сапоги замша Цвет: синий', N'images/12.png'),
(N'А112Т4', N'Ботинки', 1, 4990.00, 1, 1, 1, 3.00, 36, 41, N'Женские Ботинки демисезонные kari', N'images/1.png');

INSERT INTO dbo.[product_stock] (sku, shoe_size, quantity) VALUES
(N'B320R5', 40, 2),
(N'B320R5', 41, 4),
(N'B431R5', 42, 5),
(N'C436G5', 39, 4),
(N'C436G5', 40, 5),
(N'D268G5', 36, 6),
(N'D268G5', 37, 6),
(N'D329H3', 37, 4),
(N'D364R4', 37, 5),
(N'D572U8', 41, 2),
(N'D572U8', 44, 4),
(N'E482R4', 40, 6),
(N'E482R4', 41, 8),
(N'F427R5', 37, 5),
(N'F427R5', 38, 6),
(N'F572H7', 38, 6),
(N'F572H7', 39, 8),
(N'F635R4', 38, 5),
(N'F635R4', 39, 8),
(N'G432E4', 37, 10),
(N'G432E4', 38, 5),
(N'G531F4', 38, 4),
(N'G531F4', 39, 5),
(N'G783F5', 41, 3),
(N'G783F5', 42, 5),
(N'H535R5', 37, 3),
(N'H535R5', 38, 4),
(N'H782T5', 42, 2),
(N'H782T5', 43, 3),
(N'J384T6', 42, 6),
(N'J384T6', 43, 10),
(N'J542F5', 41, 0),
(N'K345R4', 43, 3),
(N'K358H6', 41, 2),
(N'L754R4', 38, 7),
(N'M542T5', 42, 3),
(N'N457T5', 38, 6),
(N'N457T5', 39, 7),
(N'O754F4', 37, 9),
(N'O754F4', 38, 9),
(N'P764G4', 38, 10),
(N'P764G4', 39, 5),
(N'S213E3', 41, 3),
(N'S213E3', 42, 3),
(N'S326R5', 42, 7),
(N'S326R5', 43, 8),
(N'S634B5', 42, 0),
(N'T324F5', 38, 5),
(N'А112Т4', 37, 2),
(N'А112Т4', 38, 4);

SET IDENTITY_INSERT dbo.[user_role] ON;

INSERT INTO dbo.[user_role] (role_id, name) VALUES
(1, N'Администратор'),
(2, N'Менеджер'),
(3, N'Клиент');
SET IDENTITY_INSERT dbo.[user_role] OFF;

SET IDENTITY_INSERT dbo.[user] ON;

-- Администраторы demo1–demo3, менеджеры demo4–demo6, клиенты demo7–demo10. Пароль Demo123.
INSERT INTO dbo.[user] (user_id, role_id, full_name, login, password_hash) VALUES
(1, 1, N'Пользователь 1', N'demo1', N'pbkdf2_sha256$150000$9dfd690f9e66f513e5b6e04578b3cf2f$7ed173616c213716fe219547a7ac27644580a87f77e3476dbac5de89a4c2cb82'),
(2, 1, N'Пользователь 2', N'demo2', N'pbkdf2_sha256$150000$cab486b4841c1d14bffa23a3920f523e$e1d30b476a247edfa7e44a560001b57d5b3c425fe2371a2715ac7e41f7a1eae6'),
(3, 1, N'Пользователь 3', N'demo3', N'pbkdf2_sha256$150000$d4a5563456498181ea5d61cdd14b4a08$b852c636cde84a300afb0966af4346fff1f1ec924de7a1b385277cf97ab6058f'),
(4, 2, N'Пользователь 4', N'demo4', N'pbkdf2_sha256$150000$39ff9d3783d5813a386e0bfc12dbe9e7$6f80d1c9d3bbcae2186ca798ac27ecdf1493c4d5b47ecdc2cb441897fd677461'),
(5, 2, N'Пользователь 5', N'demo5', N'pbkdf2_sha256$150000$0f9ac0002711b4396cdb67f3f5a4a3b8$fe8b207df47e63de57f4706995ae977d5678d8fd4ac577ea0efce1bb718d5b33'),
(6, 2, N'Пользователь 6', N'demo6', N'pbkdf2_sha256$150000$61cd26565d80c3ceb4050f136a335f9b$e8220f07a16f8ea284957ce57f866c5db3676fc714adfda6b0bdeceb646c37b0'),
(7, 3, N'Пользователь 7', N'demo7', N'pbkdf2_sha256$150000$717d79c003ca74b49fa354e2a731d8cf$c5dee539d17d97649720b79c84ee4f49d67400941bf22df109a7b4c53d14168f'),
(8, 3, N'Пользователь 8', N'demo8', N'pbkdf2_sha256$150000$f08726c7d7fecbc6dfd74d65b5ee11de$d06f170e3da36e7bdb7b23f1845558d4c89401167f16c05cedf96524c519b5c1'),
(9, 3, N'Пользователь 9', N'demo9', N'pbkdf2_sha256$150000$798bc28d4c65ee99399f101715fd66ba$0020560a6e087088bf1b15da0d5b85577203e9c113922f26a922c4272b43ba56'),
(10, 3, N'Пользователь 10', N'demo10', N'pbkdf2_sha256$150000$4c9940d70c7dafa183b7cb5b320df884$1c751dc17b5a1f69e0d1ddc25a157e49379ac76425b5ad4ec0d8849243832630');
SET IDENTITY_INSERT dbo.[user] OFF;

SET IDENTITY_INSERT dbo.[pickup_point] ON;

INSERT INTO dbo.[pickup_point] (pickup_point_id, address) VALUES
(1, N'420151, г. Лесной, ул. Вишневая, 32'),
(2, N'125061, г. Лесной, ул. Подгорная, 8'),
(3, N'630370, г. Лесной, ул. Шоссейная, 24'),
(4, N'400562, г. Лесной, ул. Зеленая, 32'),
(5, N'614510, г. Лесной, ул. Маяковского, 47'),
(6, N'410542, г. Лесной, ул. Светлая, 46'),
(7, N'620839, г. Лесной, ул. Цветочная, 8'),
(8, N'443890, г. Лесной, ул. Коммунистическая, 1'),
(9, N'603379, г. Лесной, ул. Спортивная, 46'),
(10, N'603721, г. Лесной, ул. Гоголя, 41'),
(11, N'410172, г. Лесной, ул. Северная, 13'),
(12, N'614611, г. Лесной, ул. Молодежная, 50'),
(13, N'454311, г.Лесной, ул. Новая, 19'),
(14, N'660007, г.Лесной, ул. Октябрьская, 19'),
(15, N'603036, г. Лесной, ул. Садовая, 4'),
(16, N'394060, г.Лесной, ул. Фрунзе, 43'),
(17, N'410661, г. Лесной, ул. Школьная, 50'),
(18, N'625590, г. Лесной, ул. Коммунистическая, 20'),
(19, N'625683, г. Лесной, ул. 8 Марта'),
(20, N'450983, г.Лесной, ул. Комсомольская, 26'),
(21, N'394782, г. Лесной, ул. Чехова, 3'),
(22, N'603002, г. Лесной, ул. Дзержинского, 28'),
(23, N'450558, г. Лесной, ул. Набережная, 30'),
(24, N'344288, г. Лесной, ул. Чехова, 1'),
(25, N'614164, г.Лесной, ул. Степная, 30'),
(26, N'394242, г. Лесной, ул. Коммунистическая, 43'),
(27, N'660540, г. Лесной, ул. Солнечная, 25'),
(28, N'125837, г. Лесной, ул. Шоссейная, 40'),
(29, N'125703, г. Лесной, ул. Партизанская, 49'),
(30, N'625283, г. Лесной, ул. Победы, 46'),
(31, N'614753, г. Лесной, ул. Полевая, 35'),
(32, N'426030, г. Лесной, ул. Маяковского, 44'),
(33, N'450375, г. Лесной ул. Клубная, 44'),
(34, N'625560, г. Лесной, ул. Некрасова, 12'),
(35, N'630201, г. Лесной, ул. Комсомольская, 17'),
(36, N'190949, г. Лесной, ул. Мичурина, 26');
SET IDENTITY_INSERT dbo.[pickup_point] OFF;

SET IDENTITY_INSERT dbo.[order_status] ON;

INSERT INTO dbo.[order_status] (status_id, name) VALUES
(1, N'Завершен'),
(2, N'Новый');
SET IDENTITY_INSERT dbo.[order_status] OFF;

SET IDENTITY_INSERT dbo.[customer_order] ON;

INSERT INTO dbo.[customer_order] (order_id, ordered_on, delivery_on, pickup_point_id, customer_id, pickup_code, status_id) VALUES
(1, '20250227', '20250420', 1, 4, N'901', 1),
(2, '20220928', '20250421', 11, 1, N'902', 1),
(3, '20250321', '20250422', 2, 2, N'903', 1),
(4, '20250220', '20250423', 11, 3, N'904', 1),
(5, '20250317', '20250424', 2, 4, N'905', 1),
(6, '20250301', '20250425', 15, 1, N'906', 1),
(7, NULL, '20250426', 3, 2, N'907', 1),
(8, '20250331', '20250427', 19, 3, N'908', 2),
(9, '20250402', '20250428', 5, 4, N'909', 2),
(10, '20250403', '20250429', 19, 4, N'910', 2);
SET IDENTITY_INSERT dbo.[customer_order] OFF;

INSERT INTO dbo.[order_item] (order_id, sku, quantity) VALUES
(1, N'F635R4', 2),
(1, N'А112Т4', 2),
(2, N'G783F5', 1),
(2, N'H782T5', 1),
(3, N'D572U8', 10),
(3, N'J384T6', 10),
(4, N'D329H3', 4),
(4, N'F572H7', 5),
(5, N'F635R4', 2),
(5, N'А112Т4', 2),
(6, N'G783F5', 1),
(6, N'H782T5', 1),
(7, N'D572U8', 10),
(7, N'J384T6', 10),
(8, N'D329H3', 4),
(8, N'F572H7', 5),
(9, N'B320R5', 5),
(9, N'G432E4', 1),
(10, N'E482R4', 5),
(10, N'S213E3', 5);

END;
IF COL_LENGTH('dbo.product','product_id') IS NULL
BEGIN
    ALTER TABLE dbo.product ADD product_id int NULL;
    EXEC(N'WITH numbered AS (SELECT product_id, ROW_NUMBER() OVER (ORDER BY sku) AS n FROM dbo.product)
           UPDATE numbered SET product_id = n');
    EXEC(N'ALTER TABLE dbo.product ALTER COLUMN product_id int NOT NULL');
    EXEC(N'ALTER TABLE dbo.product ADD CONSTRAINT UQ_product_id UNIQUE(product_id)');
END;
COMMIT;
GO
