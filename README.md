# FoundIt

Aplikasi *Lost & Found* untuk mencari dan melaporkan barang hilang atau ditemukan di lingkungan Fakultas Teknik.

## Tim

| Peran | Nama | NIM |
|---|---|---|
| Ketua | Muhammad Bintang Hidayatullah Marbun | 24/544012/TK/60468 |
| Anggota 1 | Arimbi Arum Sari | 24/541867/TK/60129 |
| Anggota 2 | Aston Hugo | 24/538303/TK/59700 |

## Fitur

**Aplikasi Desktop (Windows Forms)**
- Registrasi dan login (password disimpan dengan hash PBKDF2, bukan teks biasa)
- Mencari listing barang berdasarkan kata kunci (nama barang atau lokasi)
- Mengirim laporan barang hilang atau ditemukan
- Melihat, membuka detail, dan membatalkan laporan milik sendiri
- Panel admin: menyetujui atau menolak laporan (dengan alasan), mengubah status dan menghapus listing
- Sinkronisasi antar perangkat: data otomatis diperbarui dari database cloud setiap 15 detik (ditunda saat pengguna sedang memilih baris atau membuka dialog), dan tombol **Muat ulang** mengambil data terbaru secara manual
- Penyimpanan ke **PostgreSQL di cloud** (bukan database lokal). Aplikasi tidak berjalan tanpa koneksi database
- Unggah foto barang (JPG/PNG, opsional) saat mengirim laporan. Foto otomatis diperkecil dan disimpan di database
- Nama pelapor tampil di tabel dan detail listing; foto tampil di detail listing, detail laporan, dan jendela review admin

**Web API**
- Mencari dan melihat listing, melihat kategori dan statistik
- Registrasi akun, mengirim laporan, dan melihat laporan sendiri lewat HTTP
- Dokumentasi interaktif dengan Swagger di `/swagger`
- Mengambil foto listing (`/api/listings/{id}/image`) dan mengirim foto saat membuat laporan (base64)

## Unduh dan Jalankan (paling cepat)

Tidak perlu memasang Visual Studio atau .NET.

1. Buka halaman **[Releases](../../releases)** repositori ini dan unduh:
   - `FoundIt-Desktop-v1.0.0-win-x64.zip`
   - `FoundIt-WebApi-v1.0.0-win-x64.zip` (opsional, jika ingin memakai API)
2. Ekstrak zip.
3. Di folder hasil ekstrak, salin `appsettings.example.json` menjadi `appsettings.json`, lalu isi (lihat bagian Konfigurasi).
4. Jalankan `FoundIt.Desktop.exe`.

> Windows SmartScreen dapat menampilkan peringatan karena exe belum ditandatangani. Klik **More info → Run anyway**.

Panduan lengkap penggunaan ada di **[docs/PANDUAN_PENGGUNA.md](docs/PANDUAN_PENGGUNA.md)**.

## Konfigurasi

Semua pengaturan ada di `appsettings.json` di samping exe:

```json
{
  "ConnectionString": "Host=ISI_HOST_CLOUD;Port=5432;Database=ISI_NAMA_DB;Username=ISI_USER;Password=ISI_PASSWORD;SSL Mode=Require;Trust Server Certificate=true;Timeout=30",
  "AdminPassword": "GANTI_PASSWORD_ADMIN"
}
```

| Kunci | Fungsi |
|---|---|
| `ConnectionString` | Koneksi ke PostgreSQL di cloud (wajib). Aplikasi berhenti dengan pesan error jika kosong atau database tidak bisa dihubungi. |
| `AdminPassword` | Password akun admin. Email admin selalu `admin@foundit.local`. |

Alternatifnya, pengaturan dapat diberikan lewat environment variable `FOUNDIT_DB` dan `FOUNDIT_ADMIN_PASSWORD`.

### Menyiapkan PostgreSQL di Cloud

1. Buat database PostgreSQL gratis di penyedia cloud, misalnya [Neon](https://neon.tech) atau [Supabase](https://supabase.com).
   - Supabase: pakai alamat **Session pooler** (bukan Direct connection yang hanya IPv6).
2. Salin kredensial (host, database, user, password) ke `ConnectionString` dengan format Npgsql di atas. `SSL Mode=Require` wajib untuk database cloud.
3. Jalankan aplikasi. Seluruh tabel dibuat otomatis dari `schema.sql` saat pertama kali dijalankan (database cloud tidak perlu dibuat manual lewat aplikasi).
4. Setelah login, header aplikasi menampilkan **PostgreSQL**.

Skema tabel tersedia di [`database/schema.sql`](database/schema.sql) sebagai referensi.
Jika database sudah berisi skema FoundIt versi sebelumnya, kolom foto (`image_data`) ditambahkan otomatis. Data lama tidak hilang.

## Web API

Jalankan `FoundIt.WebApi.exe`, lalu buka **http://localhost:5000/swagger**.
Jika port 5000 sedang dipakai: `FoundIt.WebApi.exe --urls http://localhost:5050`.

| Method | Endpoint | Login | Fungsi |
|---|---|---|---|
| GET | `/api/listings?keyword=` | – | Cari listing aktif |
| GET | `/api/listings/{id}` | – | Detail satu listing |
| GET | `/api/categories` | – | Daftar kategori |
| GET | `/api/stats` | – | Statistik ringkas listing |
| POST | `/api/auth/register` | – | Daftar akun baru |
| POST | `/api/reports` | Basic Auth | Kirim laporan barang |
| GET | `/api/reports/mine` | Basic Auth | Laporan milik saya |
| GET | `/api/listings/{id}/image` | – | Foto listing (JPEG/PNG) |

Respons listing memuat `reportedBy` (nama pelapor) dan `hasImage`. Pada `POST /api/reports`, foto dikirim lewat field opsional `imageData` berisi string base64 (JPG/PNG, maksimal 2 MB).

Basic Auth memakai header `Authorization: Basic base64(email:password)`.

Contoh:

```powershell
curl http://localhost:5000/api/listings?keyword=dompet
curl http://localhost:5000/api/stats
curl -X POST http://localhost:5000/api/auth/register -H "Content-Type: application/json" `
     -d '{"name":"Budi","email":"budi@example.com","password":"Passw0rd1"}'
```

Contoh lengkap (termasuk kirim laporan) ada di [`src/FoundIt.Web.Api/FoundIt.WebApi.http`](src/FoundIt.Web.Api/FoundIt.WebApi.http).

## Use Case Diagram

![Use Case Diagram FoundIt](docs/diagram/UseCase_FoundIt.png)

Versi vektor: [`UseCase_FoundIt.svg`](docs/diagram/UseCase_FoundIt.svg)

| Aktor | Use case |
|---|---|
| **User** | Registrasi akun, login, mencari listing barang, melihat detail listing, mengirim laporan (unggah foto bersifat opsional), melihat laporan saya, melihat detail laporan, membatalkan laporan (hanya yang berstatus Pending) |
| **Admin** | Meninjau laporan pending (menyetujui, atau menolak dengan alasan), mengelola listing (mengubah status atau menghapus) |

- Admin mewarisi semua use case User (generalisasi, sesuai `Admin : User` di kode).
- Semua use case selain registrasi dan login mewajibkan pengguna sudah login.
- Menyetujui laporan membuat listing yang tampil di pencarian.

## ERD

![ERD FoundIt](docs/diagram/ERD_FoundIt.png)

Versi vektor: [`ERD_FoundIt.svg`](docs/diagram/ERD_FoundIt.svg). Skema lengkapnya ada di [`database/schema.sql`](database/schema.sql).

| Relasi | Kardinalitas | Kolom penghubung |
|---|---|---|
| users mengirim reports | 1 : 0..N | `reports.user_id` |
| users meninjau reports | 0..1 : 0..N (opsional) | `reports.reviewed_by` |
| categories mengelompokkan reports | 1 : 0..N | `reports.category_id` |
| categories mengelompokkan listings | 1 : 0..N | `listings.category_id` |
| reports dipublikasikan sebagai listings | 1 : 0..1 | `listings.report_id` (UNIQUE) |

- Admin tidak punya tabel sendiri. Admin disimpan di `users` dengan `role = 'Admin'`, sama seperti `Admin : User` di kode.
- `reviewed_by` boleh kosong karena laporan Pending belum ditinjau admin.
- Listing baru dibuat setelah laporan disetujui, dan satu laporan hanya punya satu listing.

## Class Diagram

Class diagram dibagi dua supaya terbaca: domain, serta layanan dan penyimpanan.

### Domain

![Class Diagram Domain FoundIt](docs/diagram/ClassDiagram_Domain_FoundIt.png)

Versi vektor: [`ClassDiagram_Domain_FoundIt.svg`](docs/diagram/ClassDiagram_Domain_FoundIt.svg)

| Relasi | Keterangan |
|---|---|
| `User` 1 — 0..* `Report` | User mengirim laporan |
| `Report` 1 — 0..1 `Listing` | Listing adalah publikasi dari laporan yang disetujui |
| `Category` 1 — 0..* `Listing` | Kategori mengelompokkan listing (agregasi) |
| `Admin` mewarisi `User` | Admin memakai identitas dan password user, dengan role Admin |
| `Admin` bergantung pada `Report` dan `Listing` | Admin menyetujui atau menolak laporan dan membuat listing lewat `VerifyReport` |

- `User` menyediakan `UpdateListing` dan `DeleteListing` sebagai method `virtual` (user biasa hanya boleh mengelola listing miliknya). `Admin` meng-`override` keduanya (admin boleh mengelola semua listing).
- `Report` menjaga statusnya sendiri: hanya laporan Pending yang dapat diubah, dibatalkan, disetujui, atau ditolak.
- `Listing` hanya mewakili publikasi. Detail barang (judul, lokasi, foto) tetap berada di `Report`.

### Layanan, Repository, dan Penyimpanan

![Class Diagram Layanan FoundIt](docs/diagram/ClassDiagram_Layanan_FoundIt.png)

Versi vektor: [`ClassDiagram_Layanan_FoundIt.svg`](docs/diagram/ClassDiagram_Layanan_FoundIt.svg)

- `IReportRepository` adalah abstraksi penyimpanan laporan dengan dua implementasi: `InMemoryReportRepository` dan `PostgresReportRepository`.
- `ReportService` menerima `IReportRepository` lewat constructor (dependency injection), jadi tidak bergantung pada database tertentu.
- `InMemoryAppStore` menyimpan salinan data di memori, memiliki `ReportService`, dan membaca atau menulis ke `FoundItDatabase` (PostgreSQL cloud).
- `PasswordHasher` menangani hash dan verifikasi password (PBKDF2).

## Struktur Repositori

```text
FoundIt/
├── FoundIt.slnx
├── src/
│   ├── FoundIt.Api/        Domain (User, Admin, Report, Listing, Category) dan ReportService
│   ├── FoundIt.Data/       Penyimpanan: InMemoryAppStore, PostgreSQL, PasswordHasher, schema.sql
│   ├── FoundIt.Desktop/    Aplikasi Windows Forms
│   └── FoundIt.Web.Api/    Layanan Web API (ASP.NET Core minimal API)
├── tests/
│   └── FoundIt.Api.Tests/  Unit test xUnit
├── database/schema.sql     Skema PostgreSQL (referensi)
├── docs/
│   ├── PANDUAN_PENGGUNA.md
│   ├── CARA_MENJALANKAN.md
│   └── diagram/            ERD, Use Case Diagram, dan Class Diagram (PNG dan SVG)
└── README.md
```
## Build dari Source

Kebutuhan: Windows 10/11 dan .NET 10 SDK.

```powershell
dotnet build
dotnet test
dotnet run --project src\FoundIt.Desktop
dotnet run --project src\FoundIt.Web.Api
```

Membuat exe siap pakai:

```powershell
dotnet publish src\FoundIt.Desktop -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish\FoundIt-Desktop
dotnet publish src\FoundIt.Web.Api  -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish\FoundIt-WebApi
```

Detail lebih lanjut ada di [docs/CARA_MENJALANKAN.md](docs/CARA_MENJALANKAN.md).

## Keterbatasan yang Diketahui

- Aplikasi Desktop menyimpan salinan data di memori dan menyegarkannya dari database cloud setiap 15 detik atau lewat tombol **Muat ulang**. Pembaruan otomatis ditunda selama ada baris yang dipilih, alasan penolakan sedang diisi, atau dialog terbuka, sehingga perubahan dari perangkat lain bisa tertunda sampai pengguna menekan **Muat ulang**.
- Web API belum menyegarkan data otomatis. Data hanya dimuat saat API dijalankan, jadi perubahan dari Desktop baru terlihat di API setelah API dijalankan ulang.
- Web API memakai HTTP Basic Auth sederhana (cocok untuk demo, belum memakai token/JWT).
- Satu laporan hanya dapat memiliki satu foto (maksimal 2 MB setelah diperkecil), disimpan langsung di database.
- Nama pelapor terlihat oleh semua pengguna yang membuka listing.
