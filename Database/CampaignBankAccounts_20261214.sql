-- Jalankan satu kali pada database db_donasi_kampus.
-- Tiap kampanye menyimpan rekening donasinya sendiri.
ALTER TABLE `kampanye`
    ADD COLUMN `bank_kampanye` varchar(100) NULL,
    ADD COLUMN `rekening_kampanye` varchar(100) NULL,
    ADD COLUMN `pemilik_rekening_kampanye` varchar(100) NULL;
