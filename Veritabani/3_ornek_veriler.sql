-- e-Kütüphane Otomasyonu - BMT-311 | PostgreSQL 16
-- 3/3: İlk veriler (1 ve 2. dosyalardan sonra)


-- =====================================================================
-- 4. İLK VERİLER
-- =====================================================================

SET client_min_messages = warning;   -- yükleme sırasında trigger mesajları görünmesin

INSERT INTO rol VALUES (1, 'Yönetici'), (2, 'Görevli'), (3, 'Üye');

INSERT INTO uye_tipi (tip_adi, max_kitap, odunc_gun, gunluk_ceza) VALUES
    ('Öğrenci',      3, 15, 2.00),
    ('Akademisyen', 10, 30, 1.00),
    ('İdari Personel', 5, 21, 1.50);

-- Personel (şifreler: Yonetici: Admin123!, Görevliler: Gorevli123!)
INSERT INTO kullanici (rol_id, ad, soyad, eposta, sifre_hash, telefon) VALUES
    (1, 'Sistem',  'Yöneticisi', 'admin@ekutuphane.edu.tr', crypt('Admin123!',  gen_salt('bf')), '03125550001'),
    (2, 'Akif',    'Akçay',      'akif.akcay@ekutuphane.edu.tr', crypt('Gorevli123!', gen_salt('bf')), '03125550002'),
    (2, 'Mehmet',  'Demir',      'mehmet.demir@ekutuphane.edu.tr', crypt('Gorevli123!', gen_salt('bf')), '03125550003');

-- Üyeler procedure ile eklenir (programa girmezler, şifreleri yoktur)
CALL sp_uye_ekle('Elif',   'Yıldız', 'elif.yildiz@gazi.edu.tr', '05325550004', 1::SMALLINT, '21118080001');
CALL sp_uye_ekle('Can',    'Öztürk', 'can.ozturk@gazi.edu.tr', '05325550005', 1::SMALLINT, '21118080002');
CALL sp_uye_ekle('Zeynep', 'Arslan', 'zeynep.arslan@gazi.edu.tr', '05325550006', 1::SMALLINT, '21118080003');
CALL sp_uye_ekle('Ali',    'Şahin',  'ali.sahin@gazi.edu.tr', '05325550007', 2::SMALLINT, NULL);
CALL sp_uye_ekle('Fatma',  'Çelik',  'fatma.celik@gazi.edu.tr', '05325550008', 3::SMALLINT, NULL);

INSERT INTO yayinevi (ad, sehir) VALUES
    ('Can Yayınları', 'İstanbul'),
    ('Türkiye İş Bankası Kültür Yayınları', 'İstanbul'),
    ('İthaki Yayınları', 'İstanbul'),
    ('Pearson', 'Londra'),
    ('McGraw-Hill', 'New York'),
    ('MIT Press', 'Cambridge'),
    ('Prentice Hall', 'New Jersey'),
    ('Domingo Yayınevi', 'İstanbul'),
    ('April Yayıncılık', NULL);

INSERT INTO kategori (ad, ust_kategori_id) VALUES
    ('Edebiyat', NULL), ('Bilgisayar Bilimleri', NULL),
    ('Roman', 1), ('Veritabanı', 2), ('Algoritmalar', 2), ('Yazılım Mühendisliği', 2),
    ('Bilim Kurgu', 1), ('Öykü', 1);

INSERT INTO yazar (ad, soyad, dogum_yili, ulke) VALUES
    ('George', 'Orwell', 1903, 'Birleşik Krallık'),     -- 1
    ('Stefan', 'Zweig', 1881, 'Avusturya'),             -- 2
    ('Franz', 'Kafka', 1883, 'Çekya'),                  -- 3
    ('Thomas', 'Connolly', NULL, 'Birleşik Krallık'),   -- 4
    ('Carolyn', 'Begg', NULL, 'Birleşik Krallık'),      -- 5
    ('Abraham', 'Silberschatz', NULL, 'ABD'),           -- 6
    ('Henry F.', 'Korth', NULL, 'ABD'),                 -- 7
    ('S.', 'Sudarshan', NULL, 'Hindistan'),             -- 8
    ('Thomas H.', 'Cormen', NULL, 'ABD'),               -- 9
    ('Charles E.', 'Leiserson', NULL, 'ABD'),           -- 10
    ('Robert C.', 'Martin', NULL, 'ABD'),               -- 11
    ('Lev', 'Tolstoy', 1828, 'Rusya'),                  -- 12
    ('Jack', 'London', 1876, 'ABD'),                    -- 13
    ('Mihail', 'Bulgakov', 1891, 'Rusya'),              -- 14
    ('Anthony', 'Burgess', 1917, 'Birleşik Krallık'),   -- 15
    ('Ray', 'Bradbury', 1920, 'ABD'),                   -- 16
    ('Arkadi', 'Strugatski', 1925, 'Rusya'),            -- 17
    ('Boris', 'Strugatski', 1933, 'Rusya'),             -- 18
    ('Aldous', 'Huxley', 1894, 'Birleşik Krallık'),     -- 19
    ('Matt', 'Haig', 1975, 'Birleşik Krallık'),         -- 20
    ('Adam', 'Fawer', 1970, 'ABD'),                     -- 21
    ('Fyodor', 'Dostoyevski', 1821, 'Rusya'),           -- 22
    ('İvan', 'Turgenyev', 1818, 'Rusya'),               -- 23
    ('Isaac', 'Asimov', 1920, 'ABD'),                   -- 24
    ('Robert A.', 'Heinlein', 1907, 'ABD');             -- 25

-- ISBN değerleri örnek amaçlıdır
INSERT INTO kitap (isbn, baslik, yayinevi_id, kategori_id, yayin_yili, sayfa_sayisi, dil, e_kitap_url) VALUES
    ('9789750000202', '1984', 1, 7, 1949, NULL, 'Türkçe', NULL),
    ('9789750000237', 'Satranç', 2, 8, 1942, NULL, 'Türkçe', 'https://ekutuphane.example/e/2'),
    ('9789750000251', 'Dönüşüm', 2, 8, 1915, NULL, 'Türkçe', NULL),
    ('9780000000042', 'Database Systems', 4, 4, 2015, 1440, 'İngilizce', 'https://ekutuphane.example/e/4'),
    ('9780000000059', 'Database System Concepts', 5, 4, 2019, 1376, 'İngilizce', NULL),
    ('9780000000066', 'Introduction to Algorithms', 6, 5, 2022, 1312, 'İngilizce', NULL),
    ('9780000000073', 'Clean Code', 7, 6, 2008, 464, 'İngilizce', NULL),
    ('9789750000209', 'Hayvan Çiftliği', 1, 3, 1945, NULL, 'Türkçe', NULL),
    ('9789750000216', 'İnsan Neyle Yaşar?', 2, 8, 1885, NULL, 'Türkçe', NULL),
    ('9789750000223', 'Beyaz Diş', 2, 3, 1906, NULL, 'Türkçe', NULL),
    ('9789750000230', 'Olağanüstü Bir Gece', 2, 8, 1922, NULL, 'Türkçe', NULL),
    ('9789750000244', 'Bilinmeyen Bir Kadının Mektubu', 2, 8, 1922, NULL, 'Türkçe', NULL),
    ('9789750000258', 'Köpek Kalbi', 2, 3, 1968, NULL, 'Türkçe', NULL),
    ('9789750000265', 'Otomatik Portakal', 2, 3, 1962, NULL, 'Türkçe', NULL),
    ('9789750000272', 'Fahrenheit 451', 3, 7, 1953, NULL, 'Türkçe', NULL),
    ('9789750000279', 'Uzayda Piknik', 3, 7, 1972, NULL, 'Türkçe', NULL),
    ('9789750000286', 'Cesur Yeni Dünya', 3, 7, 1932, NULL, 'Türkçe', NULL),
    ('9789750000293', 'İnsanlar', 8, 7, 2013, NULL, 'Türkçe', NULL),
    ('9789750000300', 'Gece Yarısı Kütüphanesi', 8, 3, 2020, NULL, 'Türkçe', NULL),
    ('9789750000307', 'Olasılıksız', 9, 7, 2005, NULL, 'Türkçe', NULL),
    ('9789750000314', 'Yeraltından Notlar', 2, 3, 1864, NULL, 'Türkçe', NULL),
    ('9789750000321', 'Martin Eden', 2, 3, 1909, NULL, 'Türkçe', NULL),
    ('9789750000328', 'Babalar ve Oğullar', 2, 3, 1862, NULL, 'Türkçe', NULL),
    ('9789750000335', 'Vakıf', 3, 7, 1951, NULL, 'Türkçe', NULL),
    ('9789750000342', 'Mars Yıllıkları', 3, 7, 1950, NULL, 'Türkçe', NULL),
    ('9789750000349', 'Yıldız Gemisi Askerleri', 3, 7, 1959, NULL, 'Türkçe', NULL);

INSERT INTO kitap_yazar (kitap_id, yazar_id, sira) VALUES
    (1, 1, 1),
    (2, 2, 1),
    (3, 3, 1),
    (4, 4, 1), (4, 5, 2),
    (5, 6, 1), (5, 7, 2), (5, 8, 3),
    (6, 9, 1), (6, 10, 2),
    (7, 11, 1),
    (8, 1, 1),
    (9, 12, 1),
    (10, 13, 1),
    (11, 2, 1),
    (12, 2, 1),
    (13, 14, 1),
    (14, 15, 1),
    (15, 16, 1),
    (16, 17, 1), (16, 18, 2),
    (17, 19, 1),
    (18, 20, 1),
    (19, 20, 1),
    (20, 21, 1),
    (21, 22, 1),
    (22, 13, 1),
    (23, 23, 1),
    (24, 24, 1),
    (25, 16, 1),
    (26, 25, 1);

INSERT INTO kopya (kitap_id, kopya_no, barkod, raf_konumu) VALUES
    (1, 1, 'B000101', 'A-01'), (1, 2, 'B000102', 'A-01'),
    (2, 1, 'B000201', 'A-02'), (2, 2, 'B000202', 'A-02'), (2, 3, 'B000203', 'A-02'),
    (3, 1, 'B000301', 'A-03'),
    (4, 1, 'B000401', 'C-10'), (4, 2, 'B000402', 'C-10'),
    (5, 1, 'B000501', 'C-11'),
    (6, 1, 'B000601', 'C-20'), (6, 2, 'B000602', 'C-20'),
    (7, 1, 'B000701', 'C-30'),
    (8, 1, 'B000801', 'B-01'),
    (9, 1, 'B000901', 'B-02'),
    (10, 1, 'B001001', 'B-03'),
    (11, 1, 'B001101', 'B-04'),
    (12, 1, 'B001201', 'B-05'),
    (13, 1, 'B001301', 'B-06'),
    (14, 1, 'B001401', 'B-07'),
    (15, 1, 'B001501', 'B-08'),
    (16, 1, 'B001601', 'B-09'),
    (17, 1, 'B001701', 'B-10'),
    (18, 1, 'B001801', 'B-11'),
    (19, 1, 'B001901', 'B-12'),
    (20, 1, 'B002001', 'B-13'),
    (21, 1, 'B002101', 'B-14'),
    (22, 1, 'B002201', 'B-15'),
    (23, 1, 'B002301', 'B-16'),
    (24, 1, 'B002401', 'B-17'),
    (25, 1, 'B002501', 'B-18'),
    (26, 1, 'B002601', 'B-19');

-- Örnek ödünç hareketleri (procedure + trigger zinciri ile)
--   Üye id'leri: 4 Elif, 5 Can, 6 Zeynep (öğrenci), 7 Ali (akademisyen), 8 Fatma (personel)
CALL sp_odunc_ver(4, 4, 2, NULL, CURRENT_DATE - 40);   -- Elif, Database Systems, 40 gün önce
CALL sp_kitap_iade(1, CURRENT_DATE - 20);              -- 5 gün geç iade  -> ceza 10 TL (T3)
CALL sp_ceza_ode(1);
CALL sp_odunc_ver(5, 5, 2);                            -- Can, Database System Concepts (tek kopya)
CALL sp_rezervasyon_yap(6, 5);                         -- Zeynep sıraya girer
CALL sp_odunc_ver(7, 6, 3);                            -- Ali, Introduction to Algorithms
CALL sp_odunc_ver(8, 1, 3, NULL, CURRENT_DATE - 10);   -- Fatma, 1984
CALL sp_odunc_ver(4, 7, 2, NULL, CURRENT_DATE - 20);   -- Elif, Clean Code, teslimi 5 gün gecikmiş

RESET client_min_messages;
