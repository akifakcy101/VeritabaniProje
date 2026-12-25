-- e-Kütüphane Otomasyonu - BMT-311 | PostgreSQL 16
-- 2/3: Trigger'lar, stored procedure'ler, fonksiyonlar, görünümler (1. dosyadan sonra)


-- =====================================================================
-- 2. TRIGGER'LAR
-- =====================================================================

-- T1: Ödünç eklenirken son teslim tarihini üye tipine göre hesapla
CREATE OR REPLACE FUNCTION trg_f_son_teslim() RETURNS trigger AS $$
DECLARE v_gun SMALLINT;
BEGIN
    SELECT ut.odunc_gun INTO v_gun
      FROM uye u JOIN uye_tipi ut ON ut.uye_tipi_id = u.uye_tipi_id
     WHERE u.kullanici_id = NEW.uye_id;
    NEW.son_teslim_tarihi := NEW.odunc_tarihi + v_gun;
    RAISE NOTICE 'TRIGGER %: son teslim tarihi % olarak hesaplandı', TG_NAME, to_char(NEW.son_teslim_tarihi, 'DD.MM.YYYY');
    RETURN NEW;
END $$ LANGUAGE plpgsql;

CREATE TRIGGER trg_odunc_son_teslim
BEFORE INSERT ON odunc
FOR EACH ROW EXECUTE FUNCTION trg_f_son_teslim();

-- T2: Ödünç verilen kopyanın durumunu ODUNCTE yap
CREATE OR REPLACE FUNCTION trg_f_kopya_oduncte() RETURNS trigger AS $$
BEGIN
    UPDATE kopya SET durum = 'ODUNCTE'
     WHERE kitap_id = NEW.kitap_id AND kopya_no = NEW.kopya_no;
    RAISE NOTICE 'TRIGGER %: % numaralı kopyanın durumu ODUNCTE yapıldı', TG_NAME, NEW.kopya_no;
    RETURN NULL;
END $$ LANGUAGE plpgsql;

CREATE TRIGGER trg_odunc_kopya_durum
AFTER INSERT ON odunc
FOR EACH ROW EXECUTE FUNCTION trg_f_kopya_oduncte();

-- T3: Geç iade edilen ödünç için otomatik ceza kaydı oluştur
CREATE OR REPLACE FUNCTION trg_f_gecikme_ceza() RETURNS trigger AS $$
DECLARE v_gunluk NUMERIC(6,2);
        v_gecikme INT;
BEGIN
    v_gecikme := NEW.iade_tarihi - NEW.son_teslim_tarihi;
    IF v_gecikme > 0 THEN
        SELECT ut.gunluk_ceza INTO v_gunluk
          FROM uye u JOIN uye_tipi ut ON ut.uye_tipi_id = u.uye_tipi_id
         WHERE u.kullanici_id = NEW.uye_id;
        INSERT INTO ceza (odunc_id, gecikme_gun, tutar)
        VALUES (NEW.odunc_id, v_gecikme, v_gecikme * v_gunluk);
        RAISE NOTICE 'TRIGGER %: % gün gecikme için % TL ceza yazıldı', TG_NAME, v_gecikme, v_gecikme * v_gunluk;
    END IF;
    RETURN NULL;
END $$ LANGUAGE plpgsql;

CREATE TRIGGER trg_odunc_gecikme_ceza
AFTER UPDATE OF iade_tarihi ON odunc
FOR EACH ROW
WHEN (OLD.iade_tarihi IS NULL AND NEW.iade_tarihi IS NOT NULL)
EXECUTE FUNCTION trg_f_gecikme_ceza();

-- T4: İade edilen kopyayı sıradaki rezervasyona ayır; sıra yoksa rafa koy
CREATE OR REPLACE FUNCTION trg_f_iade_kopya() RETURNS trigger AS $$
DECLARE v_rez_id INT;
BEGIN
    SELECT rezervasyon_id INTO v_rez_id
      FROM rezervasyon
     WHERE kitap_id = NEW.kitap_id AND durum = 'BEKLIYOR'
     ORDER BY talep_tarihi, rezervasyon_id
     LIMIT 1
     FOR UPDATE;

    IF FOUND THEN
        UPDATE rezervasyon
           SET durum = 'HAZIR', ayrilan_kopya_no = NEW.kopya_no,
               son_alma_tarihi = NEW.iade_tarihi + 3
         WHERE rezervasyon_id = v_rez_id;
        UPDATE kopya SET durum = 'AYRILDI'
         WHERE kitap_id = NEW.kitap_id AND kopya_no = NEW.kopya_no;
        RAISE NOTICE 'TRIGGER %: kopya sıradaki rezervasyon için ayrıldı', TG_NAME;
    ELSE
        UPDATE kopya SET durum = 'RAFTA'
         WHERE kitap_id = NEW.kitap_id AND kopya_no = NEW.kopya_no;
        RAISE NOTICE 'TRIGGER %: kopya tekrar rafa alındı', TG_NAME;
    END IF;
    RETURN NULL;
END $$ LANGUAGE plpgsql;

CREATE TRIGGER trg_odunc_iade_kopya
AFTER UPDATE OF iade_tarihi ON odunc
FOR EACH ROW
WHEN (OLD.iade_tarihi IS NULL AND NEW.iade_tarihi IS NOT NULL)
EXECUTE FUNCTION trg_f_iade_kopya();

-- T5: Katalog ve kullanıcı tablolarındaki her değişikliği işlem günlüğüne yaz
--     (trigger argümanı = tablonun birincil anahtar sütunu)
CREATE OR REPLACE FUNCTION trg_f_islem_log() RETURNS trigger AS $$
DECLARE v_kayit JSONB;
BEGIN
    v_kayit := CASE WHEN TG_OP = 'DELETE' THEN to_jsonb(OLD) ELSE to_jsonb(NEW) END;
    INSERT INTO islem_log (tablo_adi, islem, kayit_id, eski_veri, yeni_veri, kullanici_id)
    VALUES (TG_TABLE_NAME, TG_OP, v_kayit ->> TG_ARGV[0],
            CASE WHEN TG_OP <> 'INSERT' THEN to_jsonb(OLD) - 'sifre_hash' END,
            CASE WHEN TG_OP <> 'DELETE' THEN to_jsonb(NEW) - 'sifre_hash' END,
            NULLIF(current_setting('app.kullanici_id', true), '')::INT);
    RAISE NOTICE 'TRIGGER %: % tablosundaki % işlemi günlüğe yazıldı', TG_NAME, TG_TABLE_NAME, TG_OP;
    RETURN NULL;
END $$ LANGUAGE plpgsql;

CREATE TRIGGER trg_log_kitap     AFTER INSERT OR UPDATE OR DELETE ON kitap
FOR EACH ROW EXECUTE FUNCTION trg_f_islem_log('kitap_id');
CREATE TRIGGER trg_log_yazar     AFTER INSERT OR UPDATE OR DELETE ON yazar
FOR EACH ROW EXECUTE FUNCTION trg_f_islem_log('yazar_id');
CREATE TRIGGER trg_log_kategori  AFTER INSERT OR UPDATE OR DELETE ON kategori
FOR EACH ROW EXECUTE FUNCTION trg_f_islem_log('kategori_id');
CREATE TRIGGER trg_log_yayinevi  AFTER INSERT OR UPDATE OR DELETE ON yayinevi
FOR EACH ROW EXECUTE FUNCTION trg_f_islem_log('yayinevi_id');
CREATE TRIGGER trg_log_kullanici AFTER INSERT OR UPDATE OR DELETE ON kullanici
FOR EACH ROW EXECUTE FUNCTION trg_f_islem_log('kullanici_id');

-- =====================================================================
-- 3. STORED PROCEDURE VE FONKSİYONLAR
-- =====================================================================

-- P1: Yeni üye ekle (kullanici + uye tek işlemde, şifre bcrypt ile)
CREATE OR REPLACE PROCEDURE sp_uye_ekle(
    p_ad VARCHAR, p_soyad VARCHAR, p_eposta VARCHAR, p_sifre TEXT,
    p_telefon VARCHAR, p_uye_tipi_id SMALLINT, p_okul_no VARCHAR,
    INOUT p_kullanici_id INT DEFAULT NULL)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_uye_ekle çalıştı';
    IF length(p_sifre) < 6 THEN
        RAISE EXCEPTION 'Şifre en az 6 karakter olmalıdır.';
    END IF;
    INSERT INTO kullanici (rol_id, ad, soyad, eposta, sifre_hash, telefon)
    VALUES (3, p_ad, p_soyad, lower(p_eposta), crypt(p_sifre, gen_salt('bf')), p_telefon)
    RETURNING kullanici_id INTO p_kullanici_id;
    INSERT INTO uye (kullanici_id, uye_tipi_id, okul_no)
    VALUES (p_kullanici_id, p_uye_tipi_id, p_okul_no);
END $$;

-- P2: Ödünç ver - tüm iş kuralları burada kontrol edilir
DROP PROCEDURE IF EXISTS sp_odunc_ver(INT, INT, INT, INT, DATE);   -- barkodsuz eski sürüm
CREATE OR REPLACE PROCEDURE sp_odunc_ver(
    p_uye_id INT, p_kitap_id INT, p_gorevli_id INT,
    INOUT p_odunc_id INT DEFAULT NULL,
    p_tarih DATE DEFAULT CURRENT_DATE,
    p_barkod VARCHAR DEFAULT NULL)      -- barkod okutulursa kitap ve kopya barkoddan bulunur
LANGUAGE plpgsql AS $$
DECLARE
    v_max      SMALLINT;
    v_acik     INT;
    v_kopya_no SMALLINT;
    v_rez_id   INT;
    v_okunan   kopya%ROWTYPE;
BEGIN
    RAISE NOTICE 'PROCEDURE sp_odunc_ver çalıştı';
    IF p_barkod IS NOT NULL THEN
        SELECT * INTO v_okunan FROM kopya WHERE barkod = upper(p_barkod) FOR UPDATE;
        IF NOT FOUND THEN
            RAISE EXCEPTION 'Bu barkoda ait kitap yok (%).', p_barkod;
        END IF;
        p_kitap_id := v_okunan.kitap_id;
    END IF;
    -- Görevli yetkisi
    IF NOT EXISTS (SELECT 1 FROM kullanici
                    WHERE kullanici_id = p_gorevli_id AND rol_id IN (1, 2) AND aktif) THEN
        RAISE EXCEPTION 'Bu işlemi yalnızca aktif bir görevli veya yönetici yapabilir.';
    END IF;

    -- Üye aktif mi, limiti ne?
    SELECT ut.max_kitap INTO v_max
      FROM uye u
      JOIN kullanici k ON k.kullanici_id = u.kullanici_id
      JOIN uye_tipi ut ON ut.uye_tipi_id = u.uye_tipi_id
     WHERE u.kullanici_id = p_uye_id AND k.aktif;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Üye bulunamadı veya hesabı pasif.';
    END IF;

    -- Ödenmemiş ceza
    IF EXISTS (SELECT 1 FROM ceza c JOIN odunc o ON o.odunc_id = c.odunc_id
                WHERE o.uye_id = p_uye_id AND NOT c.odendi) THEN
        RAISE EXCEPTION 'Üyenin ödenmemiş cezası var; önce cezanın ödenmesi gerekir.';
    END IF;

    -- Gecikmiş iade
    IF EXISTS (SELECT 1 FROM odunc WHERE uye_id = p_uye_id
                AND iade_tarihi IS NULL AND son_teslim_tarihi < p_tarih) THEN
        RAISE EXCEPTION 'Üyenin teslim tarihi geçmiş kitabı var.';
    END IF;

    -- Ödünç limiti
    SELECT count(*) INTO v_acik FROM odunc WHERE uye_id = p_uye_id AND iade_tarihi IS NULL;
    IF v_acik >= v_max THEN
        RAISE EXCEPTION 'Üye ödünç limitine ulaştı (% kitap).', v_max;
    END IF;

    -- Aynı kitap zaten üyede mi?
    IF EXISTS (SELECT 1 FROM odunc WHERE uye_id = p_uye_id
                AND kitap_id = p_kitap_id AND iade_tarihi IS NULL) THEN
        RAISE EXCEPTION 'Bu kitabın bir kopyası zaten üyede.';
    END IF;

    -- Önce üyeye ayrılmış kopya, yoksa raftaki ilk kopya
    SELECT rezervasyon_id, ayrilan_kopya_no INTO v_rez_id, v_kopya_no
      FROM rezervasyon
     WHERE uye_id = p_uye_id AND kitap_id = p_kitap_id AND durum = 'HAZIR';

    IF p_barkod IS NOT NULL THEN
        IF v_kopya_no IS NOT NULL AND v_kopya_no <> v_okunan.kopya_no THEN
            RAISE EXCEPTION 'Üyeye % numaralı kopya ayrılmış, onu okutun.', v_kopya_no;
        ELSIF v_kopya_no IS NULL AND v_okunan.durum = 'AYRILDI' THEN
            RAISE EXCEPTION 'Bu kopya başka bir üye için ayrılmış.';
        ELSIF v_okunan.durum = 'ODUNCTE' THEN
            RAISE EXCEPTION 'Bu kopya şu anda ödünçte.';
        ELSIF v_okunan.durum IN ('KAYIP', 'HASARLI') THEN
            RAISE EXCEPTION 'Bu kopya ödünç verilemez (%).', v_okunan.durum;
        END IF;
        v_kopya_no := v_okunan.kopya_no;
    ELSIF v_kopya_no IS NULL THEN
        SELECT kopya_no INTO v_kopya_no
          FROM kopya
         WHERE kitap_id = p_kitap_id AND durum = 'RAFTA'
         ORDER BY kopya_no
         LIMIT 1
         FOR UPDATE SKIP LOCKED;
        IF NOT FOUND THEN
            RAISE EXCEPTION 'Rafta uygun kopya yok; üye rezervasyon yapabilir.';
        END IF;
    END IF;

    INSERT INTO odunc (uye_id, kitap_id, kopya_no, gorevli_id, odunc_tarihi, son_teslim_tarihi)
    VALUES (p_uye_id, p_kitap_id, v_kopya_no, p_gorevli_id, p_tarih, p_tarih)  -- son teslim T1'de yeniden hesaplanır
    RETURNING odunc_id INTO p_odunc_id;

    IF v_rez_id IS NOT NULL THEN
        UPDATE rezervasyon SET durum = 'TAMAMLANDI' WHERE rezervasyon_id = v_rez_id;
    END IF;
END $$;

-- P3: Kitap iade al (ceza ve kopya durumu trigger'larla yürür)
CREATE OR REPLACE PROCEDURE sp_kitap_iade(p_odunc_id INT, p_tarih DATE DEFAULT CURRENT_DATE)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_kitap_iade çalıştı';
    UPDATE odunc SET iade_tarihi = p_tarih
     WHERE odunc_id = p_odunc_id AND iade_tarihi IS NULL;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Açık ödünç kaydı bulunamadı (no: %).', p_odunc_id;
    END IF;
END $$;

-- P4: Rezervasyon yap (yalnızca rafta kopya yoksa)
CREATE OR REPLACE PROCEDURE sp_rezervasyon_yap(p_uye_id INT, p_kitap_id INT)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_rezervasyon_yap çalıştı';
    IF EXISTS (SELECT 1 FROM kopya WHERE kitap_id = p_kitap_id AND durum = 'RAFTA') THEN
        RAISE EXCEPTION 'Kitabın rafta kopyası var; rezervasyon yerine ödünç alınabilir.';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM kopya WHERE kitap_id = p_kitap_id
                    AND durum IN ('ODUNCTE', 'AYRILDI')) THEN
        RAISE EXCEPTION 'Kitabın ödünç verilebilir kopyası yok.';
    END IF;
    IF EXISTS (SELECT 1 FROM odunc WHERE uye_id = p_uye_id
                AND kitap_id = p_kitap_id AND iade_tarihi IS NULL) THEN
        RAISE EXCEPTION 'Bu kitap zaten üyede.';
    END IF;
    INSERT INTO rezervasyon (uye_id, kitap_id) VALUES (p_uye_id, p_kitap_id);
EXCEPTION
    WHEN unique_violation THEN
        RAISE EXCEPTION 'Bu kitap için zaten aktif bir rezervasyonunuz var.';
END $$;

-- P5: Ceza öde
CREATE OR REPLACE PROCEDURE sp_ceza_ode(p_odunc_id INT)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_ceza_ode çalıştı';
    UPDATE ceza SET odendi = TRUE, odeme_tarihi = CURRENT_DATE
     WHERE odunc_id = p_odunc_id AND NOT odendi;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Ödenmemiş ceza bulunamadı.';
    END IF;
END $$;

-- P6: Üye bilgilerini güncelle (kullanici + uye tablosu birlikte)
CREATE OR REPLACE PROCEDURE sp_uye_guncelle(
    p_uye_id INT, p_ad VARCHAR, p_soyad VARCHAR, p_eposta VARCHAR,
    p_telefon VARCHAR, p_uye_tipi_id SMALLINT, p_okul_no VARCHAR, p_aktif BOOLEAN)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_uye_guncelle çalıştı';
    UPDATE uye SET uye_tipi_id = p_uye_tipi_id, okul_no = p_okul_no
     WHERE kullanici_id = p_uye_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Üye bulunamadı.';
    END IF;
    UPDATE kullanici
       SET ad = p_ad, soyad = p_soyad, eposta = lower(p_eposta),
           telefon = p_telefon, aktif = p_aktif
     WHERE kullanici_id = p_uye_id;
END $$;

-- P7: Üye sil (ödünç geçmişi varsa silinmez)
CREATE OR REPLACE PROCEDURE sp_uye_sil(p_uye_id INT)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_uye_sil çalıştı';
    IF EXISTS (SELECT 1 FROM odunc WHERE uye_id = p_uye_id) THEN
        RAISE EXCEPTION 'Üyenin ödünç geçmişi var, silinemez. Üyeyi pasife alabilirsiniz.';
    END IF;
    DELETE FROM kullanici WHERE kullanici_id = p_uye_id AND rol_id = 3;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Üye bulunamadı.';
    END IF;
END $$;

-- P8: Rezervasyon iptal (ayrılmış kopya varsa sıradaki üyeye geçer veya rafa döner)
CREATE OR REPLACE PROCEDURE sp_rezervasyon_iptal(p_rezervasyon_id INT)
LANGUAGE plpgsql AS $$
DECLARE
    v_rez    rezervasyon%ROWTYPE;
    v_sirada INT;
BEGIN
    RAISE NOTICE 'PROCEDURE sp_rezervasyon_iptal çalıştı';
    SELECT * INTO v_rez FROM rezervasyon
     WHERE rezervasyon_id = p_rezervasyon_id AND durum IN ('BEKLIYOR', 'HAZIR') FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Aktif rezervasyon bulunamadı.';
    END IF;
    UPDATE rezervasyon SET durum = 'IPTAL' WHERE rezervasyon_id = p_rezervasyon_id;

    IF v_rez.durum = 'HAZIR' THEN
        SELECT rezervasyon_id INTO v_sirada FROM rezervasyon
         WHERE kitap_id = v_rez.kitap_id AND durum = 'BEKLIYOR'
         ORDER BY talep_tarihi, rezervasyon_id LIMIT 1;
        IF FOUND THEN
            UPDATE rezervasyon
               SET durum = 'HAZIR', ayrilan_kopya_no = v_rez.ayrilan_kopya_no,
                   son_alma_tarihi = CURRENT_DATE + 3
             WHERE rezervasyon_id = v_sirada;
        ELSE
            UPDATE kopya SET durum = 'RAFTA'
             WHERE kitap_id = v_rez.kitap_id AND kopya_no = v_rez.ayrilan_kopya_no;
        END IF;
    END IF;
END $$;

-- P9: Kitaba yeni kopya ekle (barkod otomatik verilir)
CREATE OR REPLACE PROCEDURE sp_kopya_ekle(p_kitap_id INT, p_raf VARCHAR DEFAULT NULL)
LANGUAGE plpgsql AS $$
DECLARE v_no SMALLINT;
BEGIN
    RAISE NOTICE 'PROCEDURE sp_kopya_ekle çalıştı';
    SELECT COALESCE(max(kopya_no), 0) + 1 INTO v_no FROM kopya WHERE kitap_id = p_kitap_id;
    INSERT INTO kopya (kitap_id, kopya_no, barkod, raf_konumu)
    VALUES (p_kitap_id, v_no,
            'B' || lpad(p_kitap_id::TEXT, 4, '0') || lpad(v_no::TEXT, 2, '0'), p_raf);
END $$;

-- P10: Kitap ekle (kitap + yazarları + ilk kopyası)
CREATE OR REPLACE PROCEDURE sp_kitap_ekle(
    p_isbn VARCHAR, p_baslik VARCHAR, p_yayinevi_id INT, p_kategori_id INT,
    p_yil SMALLINT, p_sayfa INT, p_raf VARCHAR, p_yazarlar INT[],
    INOUT p_kitap_id INT DEFAULT NULL)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_kitap_ekle çalıştı';
    IF COALESCE(cardinality(p_yazarlar), 0) = 0 THEN
        RAISE EXCEPTION 'En az bir yazar seçin.';
    END IF;
    INSERT INTO kitap (isbn, baslik, yayinevi_id, kategori_id, yayin_yili, sayfa_sayisi)
    VALUES (p_isbn, p_baslik, p_yayinevi_id, p_kategori_id, p_yil, p_sayfa)
    RETURNING kitap_id INTO p_kitap_id;
    INSERT INTO kitap_yazar (kitap_id, yazar_id, sira)
    SELECT p_kitap_id, y.id, y.sira FROM unnest(p_yazarlar) WITH ORDINALITY AS y(id, sira);
    CALL sp_kopya_ekle(p_kitap_id, p_raf);
END $$;

-- P11: Kitap güncelle
CREATE OR REPLACE PROCEDURE sp_kitap_guncelle(
    p_kitap_id INT, p_isbn VARCHAR, p_baslik VARCHAR, p_yayinevi_id INT, p_kategori_id INT,
    p_yil SMALLINT, p_sayfa INT, p_raf VARCHAR, p_yazarlar INT[])
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_kitap_guncelle çalıştı';
    IF COALESCE(cardinality(p_yazarlar), 0) = 0 THEN
        RAISE EXCEPTION 'En az bir yazar seçin.';
    END IF;
    UPDATE kitap SET isbn = p_isbn, baslik = p_baslik, yayinevi_id = p_yayinevi_id,
                     kategori_id = p_kategori_id, yayin_yili = p_yil, sayfa_sayisi = p_sayfa
     WHERE kitap_id = p_kitap_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Kitap bulunamadı.';
    END IF;
    DELETE FROM kitap_yazar WHERE kitap_id = p_kitap_id;
    INSERT INTO kitap_yazar (kitap_id, yazar_id, sira)
    SELECT p_kitap_id, y.id, y.sira FROM unnest(p_yazarlar) WITH ORDINALITY AS y(id, sira);
    UPDATE kopya SET raf_konumu = p_raf WHERE kitap_id = p_kitap_id;
END $$;

-- P12: Kitap sil (ödünç geçmişi varsa silinmez)
CREATE OR REPLACE PROCEDURE sp_kitap_sil(p_kitap_id INT)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_kitap_sil çalıştı';
    IF EXISTS (SELECT 1 FROM odunc WHERE kitap_id = p_kitap_id) THEN
        RAISE EXCEPTION 'Kitabın ödünç geçmişi var, silinemez.';
    END IF;
    DELETE FROM kitap WHERE kitap_id = p_kitap_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Kitap bulunamadı.';
    END IF;
END $$;

-- F1: Giriş kontrolü - e-posta + şifre doğruysa kullanıcıyı ve rolünü döndürür
CREATE OR REPLACE FUNCTION fn_giris_kontrol(p_eposta VARCHAR, p_sifre TEXT)
RETURNS TABLE (kullanici_id INT, ad_soyad TEXT, rol_adi VARCHAR)
LANGUAGE sql STABLE AS $$
    SELECT k.kullanici_id, k.ad || ' ' || k.soyad, r.rol_adi
      FROM kullanici k JOIN rol r ON r.rol_id = k.rol_id
     WHERE k.eposta = lower(p_eposta)
       AND k.aktif
       AND k.sifre_hash = crypt(p_sifre, k.sifre_hash);
$$;

-- F2: Kitap arama - başlık, yazar adı veya ISBN içinde arar; kategori filtresi isteğe bağlı
CREATE OR REPLACE FUNCTION fn_kitap_ara(p_metin TEXT, p_kategori_id INT DEFAULT NULL)
RETURNS TABLE (kitap_id INT, isbn VARCHAR, baslik VARCHAR, yazarlar TEXT, kategori VARCHAR,
               yayinevi VARCHAR, yayin_yili SMALLINT, rafta INT, toplam INT, e_kitap BOOLEAN)
LANGUAGE sql STABLE AS $$
    SELECT k.kitap_id, k.isbn, k.baslik,
           (SELECT string_agg(y.ad || ' ' || y.soyad, ', ' ORDER BY ky.sira)
              FROM kitap_yazar ky JOIN yazar y ON y.yazar_id = ky.yazar_id
             WHERE ky.kitap_id = k.kitap_id),
           c.ad, ye.ad, k.yayin_yili,
           (SELECT count(*)::INT FROM kopya kp WHERE kp.kitap_id = k.kitap_id AND kp.durum = 'RAFTA'),
           (SELECT count(*)::INT FROM kopya kp WHERE kp.kitap_id = k.kitap_id),
           k.e_kitap_url IS NOT NULL
      FROM kitap k
      JOIN kategori c       ON c.kategori_id = k.kategori_id
      LEFT JOIN yayinevi ye ON ye.yayinevi_id = k.yayinevi_id
     WHERE (p_kategori_id IS NULL OR k.kategori_id = p_kategori_id
            OR c.ust_kategori_id = p_kategori_id)
       AND (p_metin IS NULL OR p_metin = ''
            OR k.baslik ILIKE '%' || p_metin || '%'
            OR k.isbn = p_metin
            OR EXISTS (SELECT 1 FROM kitap_yazar ky JOIN yazar y ON y.yazar_id = ky.yazar_id
                        WHERE ky.kitap_id = k.kitap_id
                          AND (y.ad || ' ' || y.soyad) ILIKE '%' || p_metin || '%'))
     ORDER BY k.baslik;
$$;

-- F3: Rapor - en çok ödünç alınan kitaplar
CREATE OR REPLACE FUNCTION fn_en_cok_odunc(p_adet INT DEFAULT 10)
RETURNS TABLE (baslik VARCHAR, odunc_sayisi BIGINT)
LANGUAGE sql STABLE AS $$
    SELECT k.baslik, count(o.odunc_id)
      FROM kitap k LEFT JOIN odunc o ON o.kitap_id = k.kitap_id
     GROUP BY k.kitap_id, k.baslik
     ORDER BY count(o.odunc_id) DESC, k.baslik
     LIMIT p_adet;
$$;

-- F4: Üye arama - ad soyad, e-posta veya okul numarası içinde arar
CREATE OR REPLACE FUNCTION fn_uye_ara(p_metin TEXT)
RETURNS TABLE (uye_id INT, ad VARCHAR, soyad VARCHAR, eposta VARCHAR, telefon VARCHAR,
               uye_tipi_id SMALLINT, tip_adi VARCHAR, okul_no VARCHAR, aktif BOOLEAN,
               acik_odunc INT, borc NUMERIC)
LANGUAGE sql STABLE AS $$
    SELECT k.kullanici_id, k.ad, k.soyad, k.eposta, k.telefon,
           t.uye_tipi_id, t.tip_adi, u.okul_no, k.aktif,
           (SELECT count(*)::INT FROM odunc o
             WHERE o.uye_id = k.kullanici_id AND o.iade_tarihi IS NULL),
           (SELECT COALESCE(sum(c.tutar), 0) FROM ceza c JOIN odunc o ON o.odunc_id = c.odunc_id
             WHERE o.uye_id = k.kullanici_id AND NOT c.odendi)
      FROM uye u
      JOIN kullanici k ON k.kullanici_id = u.kullanici_id
      JOIN uye_tipi t  ON t.uye_tipi_id = u.uye_tipi_id
     WHERE p_metin = ''
        OR (k.ad || ' ' || k.soyad) ILIKE '%' || p_metin || '%'
        OR k.eposta ILIKE '%' || p_metin || '%'
        OR u.okul_no LIKE p_metin || '%'
     ORDER BY k.ad, k.soyad;
$$;

-- Görünümler (rapor ekranları)
CREATE VIEW v_aktif_odunc AS
SELECT o.odunc_id, k.ad || ' ' || k.soyad AS uye, kt.baslik, o.kopya_no,
       o.odunc_tarihi, o.son_teslim_tarihi,
       GREATEST(CURRENT_DATE - o.son_teslim_tarihi, 0) AS gecikme_gun
  FROM odunc o
  JOIN kullanici k ON k.kullanici_id = o.uye_id
  JOIN kitap kt    ON kt.kitap_id = o.kitap_id
 WHERE o.iade_tarihi IS NULL;

CREATE VIEW v_kategori_istatistik AS
SELECT c.ad AS kategori, count(DISTINCT k.kitap_id) AS kitap_sayisi,
       count(o.odunc_id) AS odunc_sayisi
  FROM kategori c
  LEFT JOIN kitap k ON k.kategori_id = c.kategori_id
  LEFT JOIN odunc o ON o.kitap_id = k.kitap_id
 GROUP BY c.ad;
