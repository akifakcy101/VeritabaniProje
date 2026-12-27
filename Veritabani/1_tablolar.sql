-- e-Kütüphane Otomasyonu - BMT-311 | PostgreSQL 16
-- 1/3: Tablolar ve kısıtlar (pgAdmin > Generate ERD için yalnız bu dosya yeterli)


-- Tarih ve saatler Türkiye saatine göre tutulsun
SET timezone = 'Europe/Istanbul';
DO $$ BEGIN
    EXECUTE format('ALTER DATABASE %I SET timezone TO %L', current_database(), 'Europe/Istanbul');
END $$;

CREATE EXTENSION IF NOT EXISTS pgcrypto;   -- crypt() / gen_salt('bf') ile şifre özeti

-- Script tekrar çalıştırılabilsin diye eski nesneler silinir
DROP VIEW  IF EXISTS v_aktif_odunc, v_kategori_istatistik CASCADE;
DROP TABLE IF EXISTS islem_log, ceza, rezervasyon, odunc, kopya, kitap_yazar, kitap,
                     yazar, kategori, yayinevi, uye, kullanici, uye_tipi, rol CASCADE;

-- =====================================================================
-- 1. TABLOLAR VE KISITLAR
-- =====================================================================

CREATE TABLE rol (
    rol_id   SMALLINT    PRIMARY KEY,
    rol_adi  VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE uye_tipi (
    uye_tipi_id  SMALLSERIAL  PRIMARY KEY,
    tip_adi      VARCHAR(30)  NOT NULL UNIQUE,
    max_kitap    SMALLINT     NOT NULL CHECK (max_kitap BETWEEN 1 AND 20),
    odunc_gun    SMALLINT     NOT NULL CHECK (odunc_gun BETWEEN 1 AND 90),
    gunluk_ceza  NUMERIC(6,2) NOT NULL CHECK (gunluk_ceza >= 0)
);

CREATE TABLE kullanici (
    kullanici_id  SERIAL       PRIMARY KEY,
    rol_id        SMALLINT     NOT NULL REFERENCES rol(rol_id),
    ad            VARCHAR(50)  NOT NULL,
    soyad         VARCHAR(50)  NOT NULL,
    eposta        VARCHAR(100) NOT NULL UNIQUE CHECK (eposta ~* '^[^@\s]+@[^@\s]+\.[^@\s]+$'),
    sifre_hash    TEXT,        -- üyeler programa girmediği için şifreleri yoktur
    telefon       VARCHAR(15)  CHECK (telefon ~ '^[0-9+ ]{10,15}$'),
    kayit_tarihi  TIMESTAMP    NOT NULL DEFAULT now(),
    aktif         BOOLEAN      NOT NULL DEFAULT TRUE,
    CONSTRAINT kullanici_sifre_check CHECK (rol_id = 3 OR sifre_hash IS NOT NULL)   -- personelin şifresi zorunlu
);

-- Üye, kullanıcının alt tipidir (rolü "Üye" olan kullanıcıya ait ek bilgiler, 1:1)
CREATE TABLE uye (
    kullanici_id  INT         PRIMARY KEY REFERENCES kullanici(kullanici_id) ON DELETE CASCADE,
    uye_tipi_id   SMALLINT    NOT NULL REFERENCES uye_tipi(uye_tipi_id),
    okul_no       VARCHAR(20) UNIQUE,
    adres         TEXT
);

CREATE TABLE yayinevi (
    yayinevi_id  SERIAL       PRIMARY KEY,
    ad           VARCHAR(100) NOT NULL UNIQUE,
    sehir        VARCHAR(50),
    telefon      VARCHAR(15)
);

CREATE TABLE kategori (
    kategori_id      SERIAL      PRIMARY KEY,
    ad               VARCHAR(50) NOT NULL UNIQUE,
    ust_kategori_id  INT         REFERENCES kategori(kategori_id) ON DELETE SET NULL,
    CHECK (ust_kategori_id IS DISTINCT FROM kategori_id)
);

CREATE TABLE yazar (
    yazar_id    SERIAL      PRIMARY KEY,
    ad          VARCHAR(50) NOT NULL,
    soyad       VARCHAR(50) NOT NULL,
    dogum_yili  SMALLINT    CHECK (dogum_yili BETWEEN 1000 AND 2100),
    ulke        VARCHAR(50)
);

CREATE TABLE kitap (
    kitap_id        SERIAL       PRIMARY KEY,
    isbn            VARCHAR(13)  NOT NULL UNIQUE CHECK (isbn ~ '^[0-9]{10}([0-9]{3})?$'),
    baslik          VARCHAR(200) NOT NULL,
    yayinevi_id     INT          REFERENCES yayinevi(yayinevi_id) ON DELETE RESTRICT,
    kategori_id     INT          NOT NULL REFERENCES kategori(kategori_id) ON DELETE RESTRICT,
    yayin_yili      SMALLINT     CHECK (yayin_yili BETWEEN 1450 AND 2100),
    sayfa_sayisi    INT          CHECK (sayfa_sayisi > 0),
    dil             VARCHAR(20)  NOT NULL DEFAULT 'Türkçe',
    ozet            TEXT,
    e_kitap_url     TEXT,                                  -- doluysa e-kitap olarak okunabilir
    eklenme_tarihi  DATE         NOT NULL DEFAULT CURRENT_DATE
);

-- Kitap <-> Yazar çoka-çok ilişkisi
CREATE TABLE kitap_yazar (
    kitap_id  INT      NOT NULL REFERENCES kitap(kitap_id) ON DELETE CASCADE,
    yazar_id  INT      NOT NULL REFERENCES yazar(yazar_id) ON DELETE RESTRICT,
    sira      SMALLINT NOT NULL DEFAULT 1 CHECK (sira > 0),   -- kapakta yazar sırası
    PRIMARY KEY (kitap_id, yazar_id)
);

-- Zayıf varlık: kopya, ait olduğu kitap olmadan tanımlanamaz (PK = kitap_id + kopya_no)
CREATE TABLE kopya (
    kitap_id    INT         NOT NULL REFERENCES kitap(kitap_id) ON DELETE CASCADE,
    kopya_no    SMALLINT    NOT NULL CHECK (kopya_no > 0),
    barkod      VARCHAR(20) NOT NULL UNIQUE,
    raf_konumu  VARCHAR(20),
    durum       VARCHAR(10) NOT NULL DEFAULT 'RAFTA'
                CHECK (durum IN ('RAFTA', 'ODUNCTE', 'AYRILDI', 'KAYIP', 'HASARLI')),
    PRIMARY KEY (kitap_id, kopya_no)
);

CREATE TABLE odunc (
    odunc_id           SERIAL   PRIMARY KEY,
    uye_id             INT      NOT NULL REFERENCES uye(kullanici_id) ON DELETE RESTRICT,
    kitap_id           INT      NOT NULL,
    kopya_no           SMALLINT NOT NULL,
    gorevli_id         INT      NOT NULL REFERENCES kullanici(kullanici_id),
    odunc_tarihi       DATE     NOT NULL DEFAULT CURRENT_DATE,
    son_teslim_tarihi  DATE     NOT NULL,                  -- trigger doldurur
    iade_tarihi        DATE,
    FOREIGN KEY (kitap_id, kopya_no) REFERENCES kopya(kitap_id, kopya_no) ON DELETE RESTRICT,
    CHECK (son_teslim_tarihi >= odunc_tarihi),
    CHECK (iade_tarihi IS NULL OR iade_tarihi >= odunc_tarihi)
);
-- Bir kopya aynı anda yalnızca bir açık ödünçte olabilir
CREATE UNIQUE INDEX ux_odunc_acik_kopya ON odunc (kitap_id, kopya_no) WHERE iade_tarihi IS NULL;
CREATE INDEX ix_odunc_uye ON odunc (uye_id);

-- Zayıf varlık: ceza, gecikmeli bir ödünce bağlıdır (1:1, PK = odunc_id)
CREATE TABLE ceza (
    odunc_id      INT          PRIMARY KEY REFERENCES odunc(odunc_id) ON DELETE CASCADE,
    gecikme_gun   INT          NOT NULL CHECK (gecikme_gun > 0),
    tutar         NUMERIC(8,2) NOT NULL CHECK (tutar >= 0),
    odendi        BOOLEAN      NOT NULL DEFAULT FALSE,
    odeme_tarihi  DATE,
    CHECK ((odendi AND odeme_tarihi IS NOT NULL) OR (NOT odendi AND odeme_tarihi IS NULL))
);

CREATE TABLE rezervasyon (
    rezervasyon_id    SERIAL      PRIMARY KEY,
    uye_id            INT         NOT NULL REFERENCES uye(kullanici_id) ON DELETE CASCADE,
    kitap_id          INT         NOT NULL REFERENCES kitap(kitap_id) ON DELETE CASCADE,
    talep_tarihi      TIMESTAMP   NOT NULL DEFAULT now(),
    durum             VARCHAR(10) NOT NULL DEFAULT 'BEKLIYOR'
                      CHECK (durum IN ('BEKLIYOR', 'HAZIR', 'TAMAMLANDI', 'IPTAL')),
    ayrilan_kopya_no  SMALLINT,
    son_alma_tarihi   DATE,
    FOREIGN KEY (kitap_id, ayrilan_kopya_no) REFERENCES kopya(kitap_id, kopya_no),
    CHECK (durum <> 'HAZIR' OR (ayrilan_kopya_no IS NOT NULL AND son_alma_tarihi IS NOT NULL))
);
-- Bir üyenin aynı kitap için tek aktif rezervasyonu olabilir
CREATE UNIQUE INDEX ux_rez_aktif ON rezervasyon (uye_id, kitap_id) WHERE durum IN ('BEKLIYOR', 'HAZIR');

CREATE TABLE islem_log (
    log_id        BIGSERIAL   PRIMARY KEY,
    tablo_adi     VARCHAR(30) NOT NULL,
    islem         VARCHAR(6)  NOT NULL CHECK (islem IN ('INSERT', 'UPDATE', 'DELETE')),
    kayit_id      TEXT,
    eski_veri     JSONB,
    yeni_veri     JSONB,
    kullanici_id  INT,        -- uygulama her bağlantıda set_config('app.kullanici_id', ...) ile verir
    zaman         TIMESTAMP   NOT NULL DEFAULT now()
);
