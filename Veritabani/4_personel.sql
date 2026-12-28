-- e-Kütüphane Otomasyonu - BMT-311 | PostgreSQL 16
-- 4: Personel (yönetici ve görevli) işlemleri. Kayıtları silmez, tekrar çalıştırılabilir.

-- T6: Sistemde en az bir aktif yönetici kalmalı
CREATE OR REPLACE FUNCTION trg_f_son_yonetici() RETURNS trigger AS $$
BEGIN
    IF TG_OP = 'UPDATE' AND NEW.rol_id = 1 AND NEW.aktif THEN
        RETURN NEW;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM kullanici
                    WHERE rol_id = 1 AND aktif AND kullanici_id <> OLD.kullanici_id) THEN
        RAISE EXCEPTION 'Sistemde en az bir aktif yönetici kalmalıdır.';
    END IF;
    RETURN CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
END $$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_son_yonetici ON kullanici;
CREATE TRIGGER trg_son_yonetici
BEFORE UPDATE OF rol_id, aktif OR DELETE ON kullanici
FOR EACH ROW
WHEN (OLD.rol_id = 1 AND OLD.aktif)
EXECUTE FUNCTION trg_f_son_yonetici();

-- P13: Personel ekle (şifre bcrypt ile özetlenir)
CREATE OR REPLACE PROCEDURE sp_personel_ekle(
    p_ad VARCHAR, p_soyad VARCHAR, p_eposta VARCHAR, p_sifre TEXT,
    p_telefon VARCHAR, p_rol_id SMALLINT)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_personel_ekle çalıştı';
    IF p_rol_id NOT IN (1, 2) THEN
        RAISE EXCEPTION 'Personel yalnızca yönetici veya görevli olabilir.';
    END IF;
    IF length(COALESCE(p_sifre, '')) < 6 THEN
        RAISE EXCEPTION 'Şifre en az 6 karakter olmalıdır.';
    END IF;
    INSERT INTO kullanici (rol_id, ad, soyad, eposta, sifre_hash, telefon)
    VALUES (p_rol_id, p_ad, p_soyad, lower(p_eposta), crypt(p_sifre, gen_salt('bf')), p_telefon);
END $$;

-- P14: Personel güncelle (şifre boş gelirse eskisi kalır)
CREATE OR REPLACE PROCEDURE sp_personel_guncelle(
    p_id INT, p_ad VARCHAR, p_soyad VARCHAR, p_eposta VARCHAR, p_sifre TEXT,
    p_telefon VARCHAR, p_rol_id SMALLINT, p_aktif BOOLEAN)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_personel_guncelle çalıştı';
    IF p_rol_id NOT IN (1, 2) THEN
        RAISE EXCEPTION 'Personel yalnızca yönetici veya görevli olabilir.';
    END IF;
    IF COALESCE(p_sifre, '') <> '' AND length(p_sifre) < 6 THEN
        RAISE EXCEPTION 'Şifre en az 6 karakter olmalıdır.';
    END IF;
    IF p_id::TEXT = current_setting('app.kullanici_id', true) AND (p_rol_id <> 1 OR NOT p_aktif) THEN
        RAISE EXCEPTION 'Kendi yöneticiliğinizi kaldıramaz, hesabınızı pasife alamazsınız.';
    END IF;
    UPDATE kullanici
       SET ad = p_ad, soyad = p_soyad, eposta = lower(p_eposta), telefon = p_telefon,
           rol_id = p_rol_id, aktif = p_aktif,
           sifre_hash = CASE WHEN COALESCE(p_sifre, '') = '' THEN sifre_hash
                             ELSE crypt(p_sifre, gen_salt('bf')) END
     WHERE kullanici_id = p_id AND rol_id IN (1, 2);
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Personel bulunamadı.';
    END IF;
END $$;

-- P15: Personel sil (ödünç işlemi yaptıysa silinmez)
CREATE OR REPLACE PROCEDURE sp_personel_sil(p_id INT)
LANGUAGE plpgsql AS $$
BEGIN
    RAISE NOTICE 'PROCEDURE sp_personel_sil çalıştı';
    IF p_id::TEXT = current_setting('app.kullanici_id', true) THEN
        RAISE EXCEPTION 'Kendi hesabınızı silemezsiniz.';
    END IF;
    IF EXISTS (SELECT 1 FROM odunc WHERE gorevli_id = p_id) THEN
        RAISE EXCEPTION 'Bu personelin ödünç işlemleri var, silinemez. Pasife alabilirsiniz.';
    END IF;
    DELETE FROM kullanici WHERE kullanici_id = p_id AND rol_id IN (1, 2);
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Personel bulunamadı.';
    END IF;
END $$;
