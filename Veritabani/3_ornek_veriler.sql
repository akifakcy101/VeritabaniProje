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

-- Üyeler procedure ile eklenir (şifre: Uye123!)
CALL sp_uye_ekle('Elif',   'Yıldız', 'elif.yildiz@gazi.edu.tr',   'Uye123!', '05325550004', 1::SMALLINT, '21118080001');
CALL sp_uye_ekle('Can',    'Öztürk', 'can.ozturk@gazi.edu.tr',    'Uye123!', '05325550005', 1::SMALLINT, '21118080002');
CALL sp_uye_ekle('Zeynep', 'Arslan', 'zeynep.arslan@gazi.edu.tr', 'Uye123!', '05325550006', 1::SMALLINT, '21118080003');
CALL sp_uye_ekle('Ali',    'Şahin',  'ali.sahin@gazi.edu.tr',     'Uye123!', '05325550007', 2::SMALLINT, NULL);
CALL sp_uye_ekle('Fatma',  'Çelik',  'fatma.celik@gazi.edu.tr',   'Uye123!', '05325550008', 3::SMALLINT, NULL);

INSERT INTO yayinevi (ad, sehir) VALUES
    ('İletişim Yayınları', 'İstanbul'),
    ('Yapı Kredi Yayınları', 'İstanbul'),
    ('Dergâh Yayınları', 'İstanbul'),
    ('Pearson', 'Londra'),
    ('McGraw-Hill', 'New York'),
    ('MIT Press', 'Cambridge'),
    ('Prentice Hall', 'New Jersey');

INSERT INTO kategori (ad, ust_kategori_id) VALUES
    ('Edebiyat', NULL), ('Bilgisayar Bilimleri', NULL),
    ('Roman', 1), ('Veritabanı', 2), ('Algoritmalar', 2), ('Yazılım Mühendisliği', 2);

INSERT INTO yazar (ad, soyad, dogum_yili, ulke) VALUES
    ('Oğuz', 'Atay', 1934, 'Türkiye'),                 -- 1
    ('Sabahattin', 'Ali', 1907, 'Türkiye'),            -- 2
    ('Ahmet Hamdi', 'Tanpınar', 1901, 'Türkiye'),      -- 3
    ('Thomas', 'Connolly', NULL, 'Birleşik Krallık'),  -- 4
    ('Carolyn', 'Begg', NULL, 'Birleşik Krallık'),     -- 5
    ('Abraham', 'Silberschatz', NULL, 'ABD'),          -- 6
    ('Henry F.', 'Korth', NULL, 'ABD'),                -- 7
    ('S.', 'Sudarshan', NULL, 'Hindistan'),            -- 8
    ('Thomas H.', 'Cormen', NULL, 'ABD'),              -- 9
    ('Charles E.', 'Leiserson', NULL, 'ABD'),          -- 10
    ('Robert C.', 'Martin', NULL, 'ABD');              -- 11

-- ISBN değerleri örnek amaçlıdır
INSERT INTO kitap (isbn, baslik, yayinevi_id, kategori_id, yayin_yili, sayfa_sayisi, dil, e_kitap_url) VALUES
    ('9789750000011', 'Tutunamayanlar',                    1, 3, 1972, 724,  'Türkçe',   NULL),
    ('9789750000028', 'Kürk Mantolu Madonna',              2, 3, 1943, 160,  'Türkçe',   'https://ekutuphane.example/e/2'),
    ('9789750000035', 'Saatleri Ayarlama Enstitüsü',       3, 3, 1961, 382,  'Türkçe',   NULL),
    ('9780000000042', 'Database Systems',                  4, 4, 2015, 1440, 'İngilizce', 'https://ekutuphane.example/e/4'),
    ('9780000000059', 'Database System Concepts',          5, 4, 2019, 1376, 'İngilizce', NULL),
    ('9780000000066', 'Introduction to Algorithms',        6, 5, 2022, 1312, 'İngilizce', NULL),
    ('9780000000073', 'Clean Code',                        7, 6, 2008, 464,  'İngilizce', NULL);

INSERT INTO kitap_yazar (kitap_id, yazar_id, sira) VALUES
    (1, 1, 1), (2, 2, 1), (3, 3, 1),
    (4, 4, 1), (4, 5, 2),
    (5, 6, 1), (5, 7, 2), (5, 8, 3),
    (6, 9, 1), (6, 10, 2),
    (7, 11, 1);

INSERT INTO kopya (kitap_id, kopya_no, barkod, raf_konumu) VALUES
    (1, 1, 'B000101', 'A-01'), (1, 2, 'B000102', 'A-01'),
    (2, 1, 'B000201', 'A-02'), (2, 2, 'B000202', 'A-02'), (2, 3, 'B000203', 'A-02'),
    (3, 1, 'B000301', 'A-03'),
    (4, 1, 'B000401', 'C-10'), (4, 2, 'B000402', 'C-10'),
    (5, 1, 'B000501', 'C-11'),
    (6, 1, 'B000601', 'C-20'), (6, 2, 'B000602', 'C-20'),
    (7, 1, 'B000701', 'C-30');

-- Örnek ödünç hareketleri (procedure + trigger zinciri ile)
--   Üye id'leri: 4 Elif, 5 Can, 6 Zeynep (öğrenci), 7 Ali (akademisyen), 8 Fatma (personel)
CALL sp_odunc_ver(4, 4, 2, NULL, CURRENT_DATE - 40);   -- Elif, Database Systems, 40 gün önce
CALL sp_kitap_iade(1, CURRENT_DATE - 20);              -- 5 gün geç iade  -> ceza 10 TL (T3)
CALL sp_ceza_ode(1);
CALL sp_odunc_ver(5, 5, 2);                            -- Can, Database System Concepts (tek kopya)
CALL sp_rezervasyon_yap(6, 5);                         -- Zeynep sıraya girer
CALL sp_odunc_ver(7, 6, 3);                            -- Ali, Introduction to Algorithms
CALL sp_odunc_ver(8, 1, 3, NULL, CURRENT_DATE - 10);   -- Fatma, Tutunamayanlar
CALL sp_odunc_ver(4, 7, 2, NULL, CURRENT_DATE - 20);   -- Elif, Clean Code, teslimi 5 gün gecikmiş

RESET client_min_messages;
