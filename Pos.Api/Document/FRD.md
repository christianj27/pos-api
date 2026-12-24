# POS App — Functional Requirements Document (FRD)
> MSMe Water & Gas | Spec Version 5.20 | App Version 1.5.0-settlement | December 24, 2026

---

## Revision History

| Version | Date | Author | Changes |
|---|---|---|---------|
| 5.20 | December 24, 2026 | — | FR-STL-014 baru — **Pengeluaran kurir/kasir pada Tutup Kas**. Kurir dan kasir kini dapat mencatat, mengubah, dan menghapus pengeluaran operasional **miliknya sendiri** dari halaman `/settlement`, satu pengeluaran per modal (modal dibuka lagi untuk pengeluaran berikutnya; tanpa input massal). Pengeluaran memakai tabel dan endpoint `Expenses` yang sama dengan FR-CSH-006, mengurangi **Kas yang seharusnya ada** pada settlement hari itu (`DayTotalsCalculator` sudah menghitung pengeluaran berdasarkan `created_by` + `expense_date`), dan tampil di Arus Kas owner dengan nama pencatatnya. Aturan service: kategori kurir/kasir dibatasi ke `fuel`, `gallon_cap`, `cleaning`, `other` (`dues`, `electricity`, `salary` tetap khusus owner); kurir/kasir hanya melihat/mengubah/menghapus pengeluarannya sendiri; tanggal harus hari ini (tunduk pada Gerbang A) atau hari kerja sebelumnya yang sudah memiliki baris settlement belum `approved` (jalur perbaikan); mencatat mundur ke tanggal tanpa baris settlement ditolak; ubah tanpa memindahkan tanggal tidak terkena Gerbang A; Gerbang B tetap berlaku. Memindahkan pengeluaran ke tanggal lain kini juga membuka baris settlement pada tanggal tujuan (berlaku untuk semua peran). Owner tidak berubah. Backend: `ExpensesController` berubah dari `OwnerOnly` menjadi `AllStaff` dan meneruskan id + peran pemanggil; `IExpenseService` menerima `callerId`/`role`; `GET /api/expenses` menerima `user_id` (owner only); `ExpenseCategoryExtensions.IsAllowedForStaff()`. Validasi baru VAL-STL-008–010. Frontend: komponen baru `SettlementExpenses` (blok Pengeluaran, modal catat/ubah, dialog hapus) beserta `SettlementExpenses.module.scss`; daftar pengeluaran pengguna pada modal detail owner (FR-STL-013) dengan kelas SCSS `.expenseRow`; `expenseService` menerima filter `userId` dan pemanggil mock untuk menerapkan aturan yang sama di mode mock; `STAFF_EXPENSE_CATEGORIES`/`STAFF_EXPENSE_CATEGORY_OPTIONS` pada `utils/expenseLabels.ts`; kolom mock-only `createdBy` pada tipe `Expense`; pratinjau settlement mock kini mengurangi pengeluaran pengguna. §14 dan §21.2 diperbarui. Tanpa migrasi dan tanpa perubahan skema. App Version dinaikkan (MINOR, requirement baru) dari `1.4.0-settlement` ke `1.5.0-settlement` pada `package.json`, `package-lock.json`, dan `Pos.Api.csproj`; akhiran `-settlement` tetap menandai build cabang `feature/settlement` agar dapat dibedakan dari produksi. |
| 5.19 | December 16, 2026 | — | Rilis aplikasi **1.3.1** (PATCH) — pembaruan keamanan dependensi frontend; tidak ada perubahan perilaku fungsional. `vite` dinaikkan dari `^8.0.10` ke `^8.4.4` dan `package-lock.json` diperbarui dalam rentang semver yang ada (antara lain `rolldown` 1.5.0, `react-router-dom` 7.18.7, `follow-redirects` 1.16.3, `eslint` 10.17.0, `typescript-eslint` 8.76.0). App Version dinaikkan ke `1.3.1` pada `package.json` dan `Pos.Api.csproj`. Kerentanan `xlsx` (GHSA-4r6h-8v6p-xvw6, GHSA-5pgg-2g8v-p4x9) belum tertangani karena registry npm tidak menyediakan versi perbaikan. Tanpa endpoint baru, tanpa migrasi, tanpa perubahan skema. |
| 5.18 | December 11, 2026 | — | FR-STL-002 diperjelas — gerbang settlement kini juga berlaku untuk penulisan kontainer: `POST /api/container-loans/bulk` (FR-CON-006) dan pencatatan kontainer kosong tanpa penjualan (FR-CON-008) ditolak bila kurir/kasir masih memiliki hari kerja sebelumnya yang belum disetujui (Gerbang A) atau bila hari ini sudah `approved` (Gerbang B), dan membuka baris settlement hari ini seperti pergerakan stok lainnya. Owner tetap bebas dari Gerbang A. Backend: `ContainerLoanService` kini menerima `ISettlementGuard`. Tanpa endpoint baru, tanpa migrasi, tanpa perubahan skema. |
| 5.17 | December 11, 2026 | — | FR-CON-008–011 baru — **Kontainer Kosong tanpa penjualan & Riwayat Kontainer** dan rilis aplikasi **1.3.0**. Kurir, kasir, dan owner kini dapat mencatat kontainer kosong yang diserahkan pelanggan **tanpa penjualan** langsung dari overlay Transaksi Baru: Langkah 2 mendapat toggle **Produk / Kontainer Kosong** berisi semua produk refillable aktif (tidak lagi terbatas pada produk di keranjang) beserta saldo kontainer pelanggan saat ini; untuk produk refillable di keranjang jumlahnya mengikuti jumlah terjual sampai diubah manual. Bila keranjang kosong, Langkah 3 menjadi konfirmasi **Pengembalian Kontainer** tanpa pembayaran yang memanggil endpoint baru `POST /api/container-returns`; server mencatat per produk satu `ContainerLoans` (kuantitas negatif, tanpa transaksi) dan satu `StockMovements` `receive`/`empty` di lokasi staf, ditautkan lewat `container_loan_id` dan berbagi satu `batch_id`. Pengembalian tampil sebagai kartu di daftar transaksi (`GET /api/container-returns?date=`) dan hanya owner yang dapat membatalkannya (pembalikan batch FR-STK-017). Peringatan lunak (tidak memblokir) bila pengembalian melebihi pinjaman. **Penjualan tanpa pelanggan** kini mencatat kontainer kosong yang diterima sebagai stok kosong tanpa pinjaman kontainer. **Riwayat Kontainer** per pelanggan (saldo awal dan akhir, setiap pinjaman/pengembalian dengan staf, lokasi, dan saldo berjalan) ditambahkan ke modal Pergerakan Stok lewat `GET /api/customers/{id}/container-history`. `GET /api/customers/{id}/container-loans` dibuka untuk semua staf dan kini mengecualikan pinjaman yang dibatalkan. Perbaikan konsistensi: Riwayat stok menampilkan nama pelanggan pada pergerakan kontainer dan menambah `transaction_id`; pergerakan yang terkait transaksi tidak dapat dibatalkan dari Riwayat; pinjaman tertaut ditandai dibatalkan di dalam transaksi DB yang sama; detail transaksi menampilkan kontainer kosong yang diterima (dari pergerakan stok, bukan baris kompensasi); pembatalan transaksi membalik kontainer kosong dari pergerakannya; Pergerakan Stok per pelanggan menghitung pengembalian tanpa penjualan sebagai Dikembalikan. Aturan validasi baru VAL-CON-006–011 dan VAL-TXN-011. Frontend: toggle dan panel kontainer di `TransactionsPage`, kartu pengembalian, bagian Riwayat Kontainer di `CustomerStockMovementModal`, metode `containerLoanService.createReturn()` / `listReturns()`, `customerService.getContainerLoans()` / `getContainerHistory()`, serta mock `stockService.reverseMovement()`. Tanpa migrasi dan tanpa perubahan skema. |
| 5.16 | October 10, 2026 | — | FR-CST-012 baru — **Penyesuaian Harga Khusus Massal** dan rilis aplikasi **1.2.0**. Owner dapat menaikkan/menurunkan harga khusus satu produk untuk banyak pelanggan sekaligus dengan **nominal tetap ±** (mis. +Rp 1.500), tanpa mengedit harga khusus pelanggan satu per satu. Dua titik masuk: (1) setelah owner menyimpan **harga dasar** yang berubah pada halaman Produk, modal penyesuaian terbuka otomatis dengan produk terkunci dan nominal terisi selisih harga (baru − lama) — owner dapat menerapkan atau melewatinya (perubahan harga dasar tetap tersimpan); (2) tombol **"Sesuaikan Harga Khusus"** (owner-only) pada halaman Pelanggan membuka modal yang sama dengan dropdown produk dan field nominal. Modal menampilkan pratinjau setiap pelanggan **aktif** yang memiliki harga khusus untuk produk tersebut (harga lama → baru) dengan checkbox (default semua tercentang); baris yang hasilnya ≤ 0 ditandai. Penerapan bersifat **atomik** (semua atau tidak sama sekali). Endpoint baru (owner-only): `GET /api/customers/pricing?product_id=` dan `POST /api/customers/pricing/bulk-adjust`. Aturan validasi baru VAL-CST-005–007. Transaksi historis tidak terpengaruh (harga di-snapshot). Frontend: komponen `BulkPricingAdjustModal`, metode `customerService.getPricingByProduct()` dan `customerService.bulkAdjustPricing()` beserta mock-nya. Tanpa migrasi dan tanpa perubahan skema. |
| 5.15 | September 22, 2026 | — | FR-CST-011 baru — **Pergerakan Stok per pelanggan**. Setiap kartu pelanggan pada halaman Pelanggan kini memiliki tombol **"Pergerakan Stok"** yang membuka modal berisi ringkasan pergerakan stok pelanggan tersebut, mengikuti pola bagian "Pergerakan Stok" pada Dashboard (FR-DSH-012) namun ter-scope ke satu pelanggan. Modal memuat date picker **Tanggal** sebagai jangkar (default hari ini WIB, maksimal hari ini) plus pemilih periode **Harian, Mingguan, Bulanan, Tahunan, Kustom** yang memakai aturan resolusi `StockPeriodRange` yang sama (Mingguan = pekan kalender Senin–Minggu, Bulanan = bulan kalender, Tahunan = tahun kalender, Kustom = rentang Dari/Sampai inklusif; rentang yang tidak lengkap, terbalik, atau di masa depan tidak memicu permintaan dan pesannya tampil sebagai keterangan berwarna danger). Metrik per produk adalah **Terjual** (kontainer terisi yang diantar ke pelanggan; untuk produk simple seluruh kuantitas dispatch) dan **Dikembalikan** (kontainer kosong yang diserahkan pelanggan kembali) — berbeda dari "Diterima" pada FR-DSH-012 yang secara struktural selalu nol untuk satu pelanggan pada produk refillable. Kepemilikan pergerakan ditentukan lewat `StockMovement.TransactionId` menuju `Transaction.CustomerId` karena `StockMovement` tidak memiliki kolom pelanggan, sehingga hanya dispatch, kembalian kontainer, dan baris pembalikannya yang dihitung; pergerakan tanpa transaksi (mis. penerimaan dari vendor) dan pinjaman kontainer manual (`adjustment`) tidak termasuk. Pergerakan yang dibatalkan (`is_reversed` atau `is_reversal`) dikecualikan dan produk tanpa aktivitas dihilangkan. Setiap baris produk dapat diketuk untuk membuka rincian per staf (Terjual dan Dikembalikan) secara akordeon di dalam modal yang sama, bukan modal bertingkat. Endpoint baru `GET /api/customers/{id}/stock-summary` menerima `period`, `date`, `start_date`, `end_date` dan mengembalikan `{ customer_id, customer_name, period, start_date, end_date, items[] }` dengan `items[]` berisi `{ product_id, product_name, product_unit, product_category, total_sold, total_returned, staff[] }`, diurutkan berdasarkan nama produk (baris staf: Terjual menurun lalu nama), `400` untuk rentang tidak valid, dan `404` bila pelanggan tidak ditemukan. Tersedia untuk **semua peran** dan **tanpa polling**. Frontend: modal baru `CustomerStockMovementModal` beserta `CustomerStockMovementModal.module.scss`, tipe `CustomerStockProductItem`, `CustomerStockStaffItem`, dan `CustomerStockSummaryResponse` pada `types/index.ts`, metode `customerService.getStockSummary()` beserta mock-nya, kolom mock-only `customerId` pada tipe `StockMovement`, seed `mockDb.stockMovements` baru agar setiap preset terisi, serta kelas SCSS `.stockBtn` pada `CustomersPage.module.scss`. Tanpa migrasi, tanpa perubahan skema, tanpa aturan validasi baru, dan tanpa bump App Version. |
| 5.14 | September 21, 2026 | — | FR-STL — **Settlement Harian (Tutup Kas)** dan rilis aplikasi **1.1.0**. Setiap kurir/kasir wajib menutup setiap hari kerja (WIB) yang memiliki aktivitas sebelum boleh mencatat pekerjaan baru, dan owner wajib menyetujui penutupan tersebut. Tabel baru: `DailySettlements` (unik per pengguna + tanggal kerja, status `open`/`submitted`/`rejected`/`approved`, angka snapshot saat diajukan), `DailySettlementMethodLines`, `DailySettlementStockLines`, `CashAdjustments`, `AuditLogs`, serta kolom `Payments.created_by`; migrasi EF `AddDailySettlement`. Dua gerbang: **Gerbang A** (ketertundaan) memblokir transaksi baru, penugasan baru, dan pergerakan stok bagi kurir/kasir yang masih memiliki hari sebelumnya belum disetujui — owner dikecualikan, dan jalur perbaikan (edit transaksi, pencatatan pembayaran atas transaksi yang harinya belum disetujui, serta pengajuan settlement) tetap diizinkan; **Gerbang B** (imutabilitas) membekukan seluruh data pada hari yang sudah disetujui dan hanya owner dapat membukanya kembali dengan alasan wajib. Selisih kas wajib nol untuk mengajukan; bila uang memang kurang atau lebih, owner mencatat koreksi **Selisih Kas** bertanda yang tampil di Arus Kas sebagai kategori `cash_variance`. Endpoint baru: `GET /api/settlements/status`, `GET /api/settlements/preview`, `GET /api/settlements`, `GET /api/settlements/{id}`, `POST /api/settlements/submit`, `POST /api/settlements/{id}/approve`, `POST /api/settlements/{id}/reject`, `POST /api/settlements/{id}/reopen`, `POST /api/settlements/adjustments`, serta `PUT /api/transactions/{id}` untuk perbaikan transaksi dengan alasan wajib dan jejak audit; `POST /api/transactions/{id}/payments` berubah dari owner-only menjadi berbasis kepemilikan sehingga kurir/kasir dapat mencatat pembayaran pada transaksinya sendiri (FR-PAY-002 dan matriks izin §14 diperbarui). Kelas baru `DayTotalsCalculator` (satu sumber angka harian) dan `SettlementGuard` (kedua gerbang, resolve peran sendiri). `CashFlowService` kini menghitung kas penjualan dari tabel `Payments` berdasarkan `paid_at` dan `created_by`, sehingga cicilan yang dicatat belakangan tidak lagi menulis ulang hari lama. Konfigurasi baru `Settlement:EnforcementStartDate` agar aktivasi fitur tidak memblokir pengguna karena riwayat lamanya. Frontend: halaman baru `/settlement` (**Tutup Kas Harian**) untuk semua peran berisi ringkasan harian, input kas fisik, rekonsiliasi stok/kontainer kendaraan, riwayat, serta aksi setujui/tolak/buka kembali/selisih kas bagi owner; modal baru `EditTransactionModal`; tombol **Tutup Kas** pada header halaman Transaksi khusus kurir dan kasir karena halaman `/lainnya` hanya untuk owner (FR-STL-012); banner pemblokiran dan penonaktifan tab tulis pada halaman Stok; kartu **Tutup Kas** pada hub Lainnya; `settlementService.ts` beserta mock-nya. Requirement baru FR-STL-001–FR-STL-012 dan VAL-STL-001–VAL-STL-007 dengan section baru §21; §10.4, §11.2, dan §14 diperbarui. Dokumen manual test baru `SETTLEMENT_TEST_PLAN.md`. Tampilan detail owner (FR-STL-013) termasuk dalam changeset yang sama: modal dari `GET /api/settlements/{id}` berisi rincian per metode pembayaran, rekonsiliasi stok kendaraan, jejak audit, catatan, serta aksi setujui, tolak, buka kembali, dan selisih kas. |
| 5.13 | September 18, 2026 | — | FR-DSH-012 diperluas — bagian **"Pergerakan Stok"** pada Dashboard kini memiliki pemilih periode sendiri (**Harian, Mingguan, Bulanan, Tahunan, Kustom**) yang **hanya memengaruhi bagian tersebut**; seluruh bagian Dashboard lain tetap memakai filter tanggal tunggal (FR-DSH-006) dan tidak terpengaruh. Mingguan = pekan kalender **Senin–Minggu**, Bulanan = bulan kalender, Tahunan = tahun kalender, Kustom = rentang tanggal mulai sampai selesai (inklusif, tidak boleh melewati hari ini); tanggal pada date picker Dashboard tetap menjadi jangkar bagi ketiga preset pertama, dan rentang terpilih selalu ditampilkan sebagai keterangan di bawah tab. Endpoint baru `GET /api/dashboard/stock-summary` menerima `period`, `date`, `start_date` dan `end_date` serta mengembalikan `{ period, start_date, end_date, items[] }`; **`daily_stock_summary` dihapus dari `GET /api/dashboard`** karena hanya bagian ini yang memakainya, sehingga peralihan periode tidak lagi memicu pengambilan ulang seluruh Dashboard dan bagian ini melakukan polling 5 detik sendiri. Backend: kelas baru `StockPeriodRange` (resolusi periode dengan pesan galat `"Periode tidak valid."`, `"Tanggal mulai dan tanggal selesai wajib diisi."`, `"Tanggal mulai harus sebelum atau sama dengan tanggal selesai."`, `"Tanggal tidak boleh di masa depan."`), record baru `StockMovementSummaryResponse`, record `DailyStockProductSummary` diganti nama menjadi `StockProductSummary`, `DashboardService.GetStockSummaryAsync` dipindahkan keluar dari `GetDashboardAsync`, dan aksi `GET /api/dashboard/stock-summary` ditambahkan pada `DashboardController`. `GET /api/stock/movements` menerima parameter baru `start_date`, `end_date`, dan `product_id` (rentang menang atas `date`, mengikuti pola `start_date` dan `end_date` Arus Kas) sehingga modal detail hanya memuat pergerakan produk pada rentang terpilih. Frontend: util baru `utils/stockPeriod.ts` (`resolveStockPeriodRange`, `formatStockPeriodCaption`, `STOCK_PERIOD_OPTIONS`), rename `DailyStockProductSummary` menjadi `StockProductSummary` serta tipe baru `StockPeriod` dan `StockMovementSummaryResponse` pada `types/index.ts`, metode `dashboardService.getStockSummary()`, `stockService.getMovements()` menerima objek query, `DashboardPage` menambah state periode dan rentang kustom, tab periode, keterangan rentang, empty state per periode (`"Tidak ada pergerakan stok pada tanggal ini."` untuk Harian dan `"Tidak ada pergerakan stok pada periode ini."` untuk periode lain), baris galat `"Gagal memuat pergerakan stok."`, serta keterangan periode pada modal detail; kelas SCSS baru `.periodTabs`, `.periodTab`, `.periodTabActive`, `.periodCustomRow`, `.periodCustomSep`, `.periodCaption`, `.periodError`, `.periodLoading`. Seed `mockDb.stockMovements` ditambah agar seluruh preset terisi pada mode mock. Tanpa endpoint pengganti, tanpa migrasi, dan tanpa bump App Version. |
| 5.12 | September 16, 2026 | — | Kebijakan versi diperkenalkan — aplikasi kini memiliki **App Version** tersendiri (`1.0.0`) yang terpisah dari **Spec Version** dokumen ini; tidak ada perubahan perilaku fungsional. Section baru **§1.5 Versioning Policy** menetapkan dua aliran penomoran tersebut, aturan naik versi aplikasi (MAJOR = batas fase/perubahan breaking, MINOR = requirement atau modul fitur baru, PATCH = perbaikan bug/teks/UX), tabel pemetaan App ↔ Spec, serta catatan agar tabel Revision History tetap 4 kolom. Header dokumen kini memuat token `Spec Version 5.12` serta `App Version 1.0.0`; `ARCHITECTURE.md` memakai token App Version yang sama. Sumber angka versi: `package.json` (`"version"`) dan `Pos.Api.csproj` (`<Version>`), di-inject saat build oleh Vite (`vite.config.ts` → `define.__APP_VERSION__` + `__APP_BUILD__` = 7 karakter commit SHA), lalu diekspos dari `src/utils/constants.ts` (`APP_VERSION`, `formatAppVersion()`). Versi ditampilkan sebagai teks redup `"Versi aplikasi 1.0.0"` di layar masuk, halaman Profil Saya, dan hub Lainnya; file baru `src/vite-env.d.ts` mendeklarasikan kedua konstanta build-time tersebut. Backend: respons `GET /api/health` bertambah field `version` yang dibaca dari assembly yang berjalan; `Pos.Api.csproj` menambah `<Version>1.0.0</Version>` dan `<IncludeSourceRevisionInInformationalVersion>false</IncludeSourceRevisionInInformationalVersion>` agar .NET tidak menempelkan akhiran `+<sha>`. Kelas SCSS baru `.appVersion` pada `LoginPage.module.scss`, `ProfilePage.module.scss`, dan `LainnyaPage.module.scss`. Tanpa endpoint baru, tanpa migrasi, tanpa perubahan skema. |
| 5.11 | September 16, 2026 | — | FR-DSH-013 didokumentasikan sebagai section §13.2 + FR-DSH-015 baru — kartu **Pendapatan** pada Dashboard resmi menjadi tombol yang membuka modal **"Rincian Metode Pembayaran"** (FR-DSH-002 diperbarui; FR-DSH-013 sebelumnya hanya tercatat di baris revisi 5.4 dan belum pernah menjadi requirement tersendiri). Modal kini juga menampilkan **rincian pendapatan per staf untuk setiap metode pembayaran** (owner only): `payment_method_breakdown[]` bertambah field `staff[]` berisi `{ staff_id, staff_name, amount, count }` — hanya transaksi `completed` pada tanggal terpilih, diurutkan `amount` menurun lalu nama staf; untuk kasir/kurir array `staff` selalu kosong (mengikuti pola `staff_revenue` FR-DSH-010) dan daftar per staf tidak dirender. Setiap kartu metode tetap menampilkan total + jumlah transaksi, ditambah baris staf (nama, nominal, jumlah transaksi) dan bar proporsi terhadap total metode tersebut; empty state per metode `"Belum ada transaksi"`. Backend: record baru `PaymentMethodStaffItem` di `Pos.Api/DTOs/Dashboard/`; `PaymentMethodBreakdownItem` bertambah field `Staff`; `DashboardService.GetDashboardAsync` menambah agregasi `GroupBy(PaymentMethod, StaffId)` khusus owner. Frontend: `PaymentMethodStaffItem` + `PaymentMethodBreakdownItem.staff` di `types/index.ts`; `computePaymentMethodBreakdown()` di mock `dashboardService` menerima flag `includeStaff`; `PaymentMethodModal` menerima prop `showStaffBreakdown` dan merender baris staf; kelas SCSS baru (`.cardDivider`, `.staffList`, `.staffTitle`, `.staffRow`, `.staffRowTop`, `.staffName`, `.staffAmount`, `.staffBar`, `.staffBarFill`, `.staffEmpty`); seed QRIS baru pada `mockDb.dashboardStats.recentTransactions`. Tanpa endpoint baru, tanpa migrasi. `payment_method_breakdown[].staff` juga didokumentasikan di API_CONTRACT.md §13. |
| 5.10 | September 16, 2026 | — | FR-CSH-006 — Pengeluaran Operasional: halaman Arus Kas (owner only) kini dapat mencatat, mengubah, dan menghapus pengeluaran operasional dengan **kategori tetap + deskripsi bebas** (contoh: bensin, iuran, listrik, tutup galon, keperluan kebersihan, gaji karyawan). Tabel baru `Expenses` (`id`, `category`, `description`, `amount`, `expense_date`, `created_by`, `created_at`) dengan enum `ExpenseCategory` disimpan sebagai string (`fuel`, `dues`, `electricity`, `gallon_cap`, `cleaning`, `salary`, `other`); migrasi EF `AddExpensesTable`. Endpoint baru owner-only: `GET /api/expenses?date=YYYY-MM-DD`, `POST /api/expenses`, `PUT /api/expenses/{id}`, `DELETE /api/expenses/{id}`. `CashFlowService` menambah sumber entri keempat — pengeluaran masuk sebagai `flow_type = cash_out` dan `category = operational_expense`, deskripsi entri `"{Label Kategori} - {Deskripsi}"`, dan timestamp entri mengikuti tanggal bisnis (`expense_date`) sehingga pengeluaran yang dicatat mundur tetap muncul pada hari yang benar. Pengeluaran otomatis menambah kartu **Kas Keluar** dan ekspor XLSX bulanan — **tetap 4 kartu ringkasan**, tanpa field baru pada `CashFlowSummary`. Aturan validasi baru: VAL-CSH-001–004. Frontend: `CashFlowPage.tsx` menambah tombol "+ Catat Pengeluaran", modal catat/ubah (dropdown Kategori, Deskripsi, Jumlah, Tanggal), aksi ikon Ubah/Hapus pada baris pengeluaran, dan dialog konfirmasi hapus; file baru `expenseService.ts` + `utils/expenseLabels.ts`; seed `mockDb.expenses`; label kategori `operational_expense` di `cashFlowExport.ts`; kelas SCSS baru (`.headerAction`, `.rowRight`, `.rowActions`, `.iconBtn`, `.iconBtnDanger`, `.formFields`, `.formError`). |
| 5.9 | September 16, 2026 | — | FR-DSH-014 — Ringkasan Pinjaman Kontainer: new **"Kontainer Pelanggan"** section added to the Dashboard immediately below **"Hutang Pelanggan"** (FR-DSH-009) and above **"Pergerakan Stok"** (FR-DSH-012). It mirrors the container balance list of FR-CON-005 as a **read-only accordion** — one collapsed row per customer showing the name plus a summary `"{N} produk · {M} unit"`, expanding to one row per product with that product's net container balance. The two direction sections of FR-CON-005 are kept: **"Pelanggan memegang kontainer kami"** (net > 0, amber) and **"Kontainer pelanggan ada di kami"** (net < 0, blue). Visible to **all roles store-wide** and **not date-filtered** (current live state, same as FR-DSH-004/009). Active customers only, reversed loans (`is_reversed = true`) excluded, net = 0 pairs omitted, no search input, no row actions, and **no change to the Stock page Kontainer tab** (FR-CON-005/006/007). Backend: new `ContainerLoanSummaryItem` record in `Pos.Api/DTOs/Dashboard/`; `DashboardResponse` gains `container_loans`; `DashboardService.GetDashboardAsync` aggregates `Σ quantity` per customer + product. Frontend: `ContainerLoanSummaryItem` interface + `DashboardStats.containerLoans` in `types/index.ts`; `computeContainerLoanSummary()` helper in the `dashboardService.ts` mock; new `groupContainerLoans()` helper and `ContainerLoanCustomerRow` component added to `DashboardPage.tsx`; new `.containerLoan*` classes in `DashboardPage.module.scss`. No new endpoint and no migration. |
| 5.8 | September 15, 2026 | — | FR-STK-013 updated — Setiap baris produk pada tab **Tukar Agent** kini memiliki input baru **"Harga Beli Satuan (Rp)"**. Frontend mengisi otomatis field per-item **"Biaya Pembelian (Rp)"** = `harga beli satuan × Jml Terisi Diterima` (biaya dibayar untuk stok terisi yang diterima dari agent); nilai hasil hitung itu tetap dapat diubah manual sebagai override — begitu diubah manual, perhitungan otomatis berhenti sampai field dikosongkan kembali (mengosongkan field langsung menghitung ulang dari harga satuan × jumlah terisi). Baris **Total Biaya Pembelian** tidak berubah (`Σ Biaya Pembelian` per item), sehingga kini ikut terisi otomatis. Nilai `purchase_cost` yang dikirim ke `POST /api/stock/vendor-exchange/bulk` **tidak berubah** (tetap total per item) — **tanpa perubahan backend/API** dan tanpa migrasi. Frontend: `StockPage.tsx` — `VendorItem` menambah `unit_purchase_cost` + `cost_overridden`; helper `newVendorItem()` + `computeVendorItemCost()` baru; `updateVendorItem()` menghitung ulang total saat harga satuan / jumlah terisi berubah; baris memakai kelas baru `.itemRowControls2Start`. |
| 5.7 | September 15, 2026 | — | FR-CST-004 dirombak + FR-CST-010 baru — **Daftar pelanggan hanya menampilkan pelanggan aktif** dan tombol "Nonaktifkan" berubah menjadi **"Hapus"**. `GET /api/customers` kini menyaring `is_active = true` secara default (param `active_only`, default `true`; kirim `active_only=false` untuk menyertakan pelanggan yang sudah dihapus). Endpoint baru `DELETE /api/customers/{id}` melakukan **soft delete** (`is_active = false`) dan mengembalikan `204` — baris tetap disimpan agar riwayat transaksi, riwayat hutang, pinjaman kontainer, dan harga khusus tidak hilang (mengikuti pola `DELETE /api/users/{id}`). UI reaktivasi dihapus: tombol "Aktifkan" tidak ada lagi dan pelanggan yang dihapus hanya dapat dipulihkan di level database. Backend: default `ICustomerService.GetAllAsync` `activeOnly` diubah `false` → `true`; `ICustomerService.DeleteAsync` + `CustomerService.DeleteAsync` ditambahkan; `CustomersController.GetAll` default `activeOnly = true`; aksi `[HttpDelete("{id:guid}")]` baru. Frontend: `customerService.deactivate()`/`reactivate()` digantikan `customerService.remove()`; mock `list` memfilter `isActive`; aksi "Hapus" pada `CustomersPage` memakai `ConfirmDialog` berjudul "Hapus Pelanggan" dan menampilkan peringatan berisi sisa hutang bila pelanggan masih memiliki hutang; badge Aktif/Tidak Aktif dan gaya kartu `.cardInactive` dihapus (`.deactivateBtn` → `.deleteBtn`, `.activateBtn` dihapus). Mock: seed pelanggan non-aktif kedua (`cust-5`, masih berhutang) ditambahkan; total hutang pada `dashboardService` mock ikut menyaring pelanggan aktif agar konsisten dengan backend. |
| 5.6 | September 15, 2026 | — | FR-CON-007 — Pencarian Pelanggan pada Tab Kontainer: tab **Kontainer** (`StockPage`, owner only) kini memiliki input pencarian di atas daftar saldo kontainer untuk memfilter pelanggan berdasarkan **nama** (case-insensitive, substring) — pola interaksi yang sama dengan FR-CST-009, namun **hanya nama** tanpa nomor telepon karena `ContainerLoanResponse` tidak memuat data telepon dan FR ini tidak menambah field API. Filter diterapkan **client-side** terhadap entri net yang sudah diagregasi dan berlaku untuk **kedua** seksi (net > 0 dan net < 0); `GET /api/container-loans` tidak berubah. Placeholder: `"Cari nama pelanggan..."`; input hanya dirender bila tab memiliki minimal satu entri net ≠ 0. Empty state baru saat tidak ada hasil: `"Tidak ada pelanggan yang ditemukan."` (state lama `"Tidak ada transaksi kontainer aktif."` tetap untuk tab tanpa data). Frontend: `StockPage.tsx` menambah state `containerSearch`, perhitungan `searchQuery` + `filteredEntries` di dalam blok agregasi net tab Kontainer (dipakai untuk menurunkan `positiveEntries`/`negativeEntries`), dan `<Input>` di atas daftar di dalam `.searchWrap`; `StockPage.module.scss` menambah kelas `.searchWrap`. Tanpa perubahan backend/API. |
| 5.5 | September 14, 2026 | — | FR-CST-009 — Pencarian Pelanggan: halaman Pelanggan (`CustomersPage`) kini memiliki input pencarian di atas daftar pelanggan untuk memfilter berdasarkan **nama** (case-insensitive) dan **nomor telepon** (substring) — pola yang sama dengan pemilih pelanggan pada FR-TXN-001 Langkah 1. Filter diterapkan **client-side** terhadap daftar yang sudah dimuat (sudah ter-scope role mengikuti FR-CST-008); `GET /api/customers` tidak berubah. Placeholder: `"Cari nama atau nomor HP..."`. Pencarian berlaku untuk pelanggan aktif maupun tidak aktif; input hanya tampil saat daftar tidak kosong. Empty state baru saat tidak ada hasil: `"Tidak ada pelanggan yang ditemukan."` Frontend: `CustomersPage.tsx` menambah state `search` + `filteredCustomers` (`useMemo`) dan merender `<Input>` di dalam `.searchWrap`; `CustomersPage.module.scss` menambah kelas `.searchWrap`. Tanpa perubahan backend/API. |
| 5.4 | June 4, 2026 | — | FR-DSH-013 — Metode Pembayaran Breakdown: "Pendapatan" stat card on Dashboard is now clickable. Clicking opens a modal showing today's revenue breakdown by payment method (Tunai, Transfer, QRIS) displayed as three summary cards. Each card shows payment method name + icon, total amount (formatted currency), and transaction count. Today's data only (date-filter-independent). Role-scoped: Owner sees store-wide breakdown; Kasir/Kurir see only their own transactions' breakdown. All roles can view this modal. Backend: `PaymentMethodBreakdownItem` record added to `Pos.Api/DTOs/Dashboard/`; `DashboardResponse` extended with `payment_method_breakdown` field; `DashboardService.GetDashboardAsync` computes aggregated revenue per payment method (cash, transfer, qris) with role-scoping identical to other stats; new query groups transactions by `PaymentMethod` string and sums `PaidAmount` per method. Frontend: new `PaymentMethodBreakdownItem` interface added to `types/index.ts`; `DashboardStats` extended with `paymentMethodBreakdown?` field; new `PaymentMethodModal` component (props: `paymentBreakdown`, `isOpen`, `onClose`) rendering three summary cards in responsive grid with icon + amount + count per method; `DashboardPage` adds state `paymentModalOpen`, wraps Pendapatan StatCard in clickable div (cursor: pointer; opens modal on click), renders `<PaymentMethodModal>` at end of JSX. Mock: `dashboardService.ts` adds `computePaymentMethodBreakdown()` helper to group transactions by `paymentMethod` and aggregate; both owner and non-owner return statements include computed `paymentMethodBreakdown`. New SCSS module `PaymentMethodModal.module.scss` with responsive grid layout and colored method icons (green = cash, blue = transfer, orange = qris). |
| 5.3 | June 2, 2026 | — | FR-STK-007 updated — Defect write-off logic corrected for refillable products. Refillable defect restricted to `filled` container status only; server atomically creates two `StockMovement` records with shared `BatchId` (filled-out `FromLocationId` + empty-in `ToLocationId = same location`). Defect on empty containers blocked at UI and backend. Simple products unchanged. Backend: `CreateMovementAsync` returns `400 "Untuk produk refillable, defek hanya berlaku untuk kontainer terisi."` for empty-container defect on refillable. Frontend: Status Kontainer dropdown shows only "Terisi" for refillable; hidden for simple; product change resets container_status; label updated to required; subtitle added. FR-STK-009 extended to cover Defek tab. Mock: refillable filled defect now does `quantityFilled -= qty` AND `quantityEmpty += qty`. |
| 5.2 | June 2, 2026 | — | FR-DSH-012 updated — "Pergerakan Stok" reworked from delta model to **sold/received model**. `daily_stock_summary` array now carries `total_sold` and `total_received` per product instead of `net_filled_delta`, `net_empty_delta`, `net_simple_delta`, and the `breakdown` array. **Sold** = `dispatch` movements: Refillable → filled-container qty only; Simple → all dispatch qty. **Received** = inbound movements (`to_location_id != null && from_location_id == null`): Refillable → filled-container qty only; Simple → all inbound qty. Products with zero activity in both dimensions are excluded. The detail modal (opened by clicking a product row) now shows a **per-staff sold/received table** (`computeStaffBreakdown`) instead of the old per-movement list; `is_owner` check and purchase-cost total row removed. Backend: `DailyMovementBreakdownItem` DTO record removed; `DailyStockProductSummary` record fields changed to `TotalReceived`/`TotalSold`; `DashboardService.GetDashboardAsync` computation rewritten. Frontend: `DailyMovementBreakdownItem` interface removed from `types/index.ts`; `DailyStockProductSummary` updated; `DeltaChip` component removed; `DailyStockSummaryRow` shows Terjual/Diterima chips; `StockMovementDetailModal` rebuilt with `computeStaffBreakdown` helper; new `.staffSummaryHeader`/`.staffSummaryRow`/`.staffSummaryName`/`.staffSummaryCell`/`.staffSummaryZero` SCSS classes added; `dashboardService.ts` mock rewritten accordingly. |
| 5.1 | May 29, 2026 | — | FR-STK-009, FR-STK-015, FR-TXN-021 upgraded from soft warning to **hard block** — negative stock is now strictly forbidden. When any item would result in negative stock the operation is blocked entirely: the warning dialog now shows only a "Tutup" dismiss button and the submit action is never invoked. Frontend: `ConfirmDialog` `onConfirm` prop made optional; all three negative-stock dialogs (`txConfirmOpen` in `TransactionsPage`, `transferConfirmOpen` + `bulkLoanConfirmOpen` in `StockPage`) have their `onConfirm` removed and their `cancelText` changed to "Tutup". FRD: FR-STK-009 renamed "Negative stock hard block"; FR-STK-015 and FR-TXN-021 updated accordingly. |
| 5.0 | May 29, 2026 | — | FR-TXN-009 updated — Transaction cancellation is now restricted to **Owner only**. Kurir and Kasir can no longer cancel transactions, even their own. Backend: `TransactionService.UpdateStatusAsync` replaces the `kurir`/`kasir` ownership check with a blanket owner-only guard — returns `400 "Hanya owner yang dapat membatalkan transaksi."` for non-owner callers. Frontend: `TransactionsPage` cancel button (`Batalkan`) is now wrapped with an `isOwner` guard and is no longer rendered for Kurir/Kasir. ARCHITECTURE.md updated: `PUT /api/transactions/{id}/status` authorization changed from "owner can cancel any; kurir/kasir can cancel own only" to "owner only". |
| 4.9 | May 26, 2026 | — | FR-DSH-012 — Dashboard Daily Stock Movement Summary: new "Pergerakan Stok" section added to Dashboard above "Stok Gudang". Shows per-product aggregated net stock movement deltas for the selected date (all non-cancelled movements). Cancelled movements (`is_reversed = true` AND `is_reversal = true`) are excluded. Each product row is clickable to open a detail modal showing individual movements with time, type, quantity, container status, location, and staff; purchase cost visible to owner only. Deltas are color-coded: green for stock in, red for stock out. Breakdown groups by movement type (Terima/Kirim/Transfer/Defek/Produksi/Penyesuaian). Section is visible to all roles store-wide (same as Stok Gudang). Backend: `GET /api/dashboard` response extended with `daily_stock_summary` array; new DTO records `DailyMovementBreakdownItem` and `DailyStockProductSummary` added to `Pos.Api/DTOs/Dashboard/`; `DashboardService.GetDashboardAsync` computes per-product movement aggregates for the date. Frontend: new `DailyMovementBreakdownItem` and `DailyStockProductSummary` interfaces added to `types/index.ts`; `DashboardStats` extended with `dailyStockSummary`; mock computation added to `dashboardService.ts`; new `DailyStockSummaryRow` and `StockMovementDetailModal` sub-components in `DashboardPage.tsx`; new styles in `DashboardPage.module.scss`. Detail modal calls existing `GET /api/stock/movements?date=YYYY-MM-DD` and filters by product client-side. |
| 4.8 | May 28, 2026 | — | FR-CON-006 upgraded — Kontainer Manual form now records stock movements: `BulkCreateContainerLoanRequest` gains required `location_id` (shared) and per-item `container_status` (`filled`/`empty`). `ContainerLoanService.CreateBulkAsync` now creates one `StockMovement` (type `Adjustment`) per item in the same DB transaction, using a shared `BatchId`. Movement direction: lending to customer → `FromLocationId = locationId`, returning from customer → `ToLocationId = locationId`. Frontend: `BulkContainerLoanItem` and `CreateBulkContainerLoanRequest` types extended; `StockPage` bulk loan form gains a Location `<Select>` (shared) and per-item Status Kontainer `<Select>` (Terisi/Kosong); validation guards added for empty location and containerStatus. New validation rules VAL-CON-004 (location required) and VAL-CON-005 (containerStatus must be filled/empty). |
| 4.7 | May 27, 2026 | — | FR-STK-018 upgraded to bulk multi-item form: Penyesuaian tab now matches the Receive/Transfer cart pattern — shared Lokasi + shared Catatan; per-item rows with product selector, status kontainer, quantity, and per-item `+`/`−` direction toggle (green = Tambah, red = Kurangi). New backend endpoint `POST /api/stock/adjustment/bulk`; old single-item `POST /api/stock/adjustment` kept. Frontend: `AdjustItem` interface, `adjustShared`+`adjustItems` state, `adjustBulk()` service method, `updateAdjustItem`/`removeAdjustItem`/`addAdjustItem` helpers. |
| 4.6 | May 25, 2026 | — | FR-STK-017, FR-STK-018, FR-CON-006 — Stock management enhancements: (1) Stock movement reversal — owner can cancel any non-dispatch, non-already-reversed movement via "Batalkan" button in Riwayat tab; reversal is atomic and batch-aware (all movements sharing a `batch_id` are reversed together); cancelled rows show strikethrough + "Dibatalkan" badge; compensating "Koreksi" movements are created with `is_reversal = true`; `purchase_cost` is excluded from cash flow and dashboard when `is_reversed = true`. (2) Stock adjustment tab — owner can create `adjustment` type movements to reconcile physical vs system stock; positive qty = stock in, negative = stock out; note is required. (3) Standalone container loan — "+ Kontainer Manual" button in Kontainer tab opens a form with direction toggle ("Pinjam ke Pelanggan" / "Terima dari Pelanggan"), customer selector, and multi-item product rows; calls `POST /api/container-loans/bulk`. Backend: `StockMovement` model gains `batch_id` (UUID nullable), `is_reversed` (bool), `is_reversal` (bool) + EF migration `AddBatchIdAndReversalToStockMovement`; `MovementType` enum gains `Adjustment`; `StockService` assigns `BatchId` to all movement create paths; new `ReverseMovementAsync` and `AdjustmentAsync` service methods; new `POST /api/stock/movements/{id}/reverse` and `POST /api/stock/adjustment` endpoints (owner only); `ContainerLoanService` adds `CreateBulkAsync`; new `POST /api/container-loans/bulk` endpoint. Frontend: `MovementType` union extended with `'adjustment'`; `StockMovement` type extended with `batchId?`, `isReversed?`, `isReversal?`; new `BulkContainerLoanItem` and `CreateBulkContainerLoanRequest` types; new `stockService.reverseMovement()` and `stockService.adjust()` methods; new `containerLoanService.createBulk()` method; `StockPage` gains Batalkan button + reversal badges in Riwayat tab, new Penyesuaian tab, and Kontainer Manual inline form. |
| 4.3 | May 25, 2026 | — | FR-CST-008 — Konfidensial Pelanggan: Owner dapat menandai pelanggan sebagai konfidensial menggunakan toggle checkbox pada form buat/edit pelanggan. Pelanggan konfidensial hanya terlihat oleh owner — kasir dan kurir tidak dapat melihatnya di daftar `CustomersPage` maupun di pemilih pelanggan (Langkah 1) `TransactionsPage`. Filter diterapkan server-side: `GET /api/customers` menyaring `is_confidential = true` untuk pemanggil non-owner. Owner melihat badge "Konfidensial" (pink) pada kartu pelanggan di daftar. Backend: field `IsConfidential` (boolean, default `false`) ditambahkan ke model `Customer`; field disertakan di `CustomerResponse`, `CreateCustomerRequest`, `UpdateCustomerRequest`; `CustomerService.GetAllAsync` menerima parameter `userRole` dan menerapkan filter kondisional; `CustomersController` mengambil role dari JWT claims dan meneruskannya ke service; perubahan `is_confidential` dalam `PUT /api/customers/{id}` diabaikan untuk non-owner. EF migration baru: `AddConfidentialToCustomer`. Frontend: field `isConfidential?` ditambahkan ke tipe `Customer`; `customerService.list(role?)` menerima role untuk simulasi filter mock; `CustomersPage` menampilkan checkbox "Konfidensial" (owner-only) di form dan badge pada kartu; `TransactionsPage.load()` meneruskan role ke `customerService.list()`. |
| 4.2 | May 22, 2026 | — | FR-DSH-011 — Dashboard accessible to all roles (owner, kasir, kurir). Kasir/kurir restrictions: Biaya Pembelian stat card hidden; Biaya Pembelian row in bar chart detail panel hidden; Pendapatan per Staf pie chart section hidden. All transaction-derived stats (Pendapatan, Transaksi, Biaya Pembelian, Piutang Terbayar, Pendapatan 7 Hari, Transaksi Terkini) scoped server-side to the authenticated user for kasir/kurir. Hutang Pelanggan, Stok Gudang, Stok Rendah shown store-wide for all roles. Backend: `DashboardController` authorization changed from `OwnerOnly` to `Authorize` (all authenticated); `userId` and `role` extracted from JWT claims; `DashboardService.GetDashboardAsync` accepts `userId` + `role`, uses `IQueryable<T>` with conditional `.Where(t => t.StaffId == userId)` / `.Where(m => m.CreatedBy == userId)` for non-owners; `staffRevenue` always empty for kasir/kurir. Frontend: `/dashboard` route allows `['owner','kasir','kurir']`; BottomNav adds Dashboard as first item for kasir/kurir (4→5 items each); `DashboardPage` uses `useAuth()` and conditionally hides owner-only sections. |
| 4.1 | May 21, 2026 | — | FR-ASG-LOC — Assignment location selection: Owner/Kasir must pick a stock source location (any active warehouse or vehicle) in Step 1 of assignment creation. The chosen location is stored on the assignment (`location_id`) and pre-filled + locked as the Lokasi Stok when Kurir fulfills the assignment in the transaction overlay. Kurir's own new (non-assignment) delivery transactions continue to auto-fill from the kurir's assigned vehicle as before. Backend: `location_id` (nullable UUID FK) added to `DeliveryAssignments`; `CreateAssignmentRequest` extended with required `LocationId`; `AssignmentResponse` returns `location_id` + `location_name`; `FulfillAsync` uses stored location with vehicle fallback for old records. New EF migration `AddLocationToAssignment`. Frontend: `DeliveryAssignment` type extended; `assignmentService` updated; `TransactionsPage` Step 1 gains a location picker and the Step 2 locked fields show Lokasi Stok. |
| 4.0 | May 21, 2026 | — | FR-DSH-010 — Pendapatan per Staf pie chart: Owner sees a pie chart below "Pendapatan 7 Hari" on the Dashboard showing revenue (`paid_amount`) per staff member for the selected date. Only completed transactions are counted. Each slice is labelled with the staff name and percentage share; tooltip shows formatted currency + percentage. Empty state shown when no revenue exists for the selected date. Backend `GET /api/dashboard` response extended with `staff_revenue` array (`staff_id`, `staff_name`, `revenue`, `transaction_count`); sorted by revenue descending. No new endpoint. Frontend: `PieController`, `ArcElement`, `Legend` added to Chart.js registry; new `StaffRevenueSummary` type; mock computes from `recentTransactions` seed data. |
| 3.9 | May 20, 2026 | — | FR-CSH-005 — Monthly cash flow export to XLSX: Owner can pick a calendar month (month/year picker, default = current month, max = current month) on the Arus Kas page and download a `.xlsx` report covering the entire calendar month. Report is generated client-side using SheetJS (`xlsx`). Two sheets: **Ringkasan Bulanan** (daily breakdown table: Tanggal, Kas Masuk, Kas Keluar, Net Kas, Piutang Baru — one row per day, total row at bottom, preceded by aggregate summary block) and **Detail Transaksi** (all individual entries sorted oldest first: No, Tanggal, Waktu, Jenis Arus, Kategori, Keterangan, Dicatat Oleh, Jumlah). File name: `LaporanArusKas_YYYY-MM_diekspor_YYYYMMDD.xlsx`. Backend `GET /api/cash-flow` extended with optional `start_date` + `end_date` query params (YYYY-MM-DD); when both present, returns aggregate summary for the full range — `date` param is ignored. Same `CashFlowSummaryResponse` DTO reused; no new endpoint or type needed. New utility: `src/utils/cashFlowExport.ts`. New service method: `cashFlowService.getRange(startDate, endDate)`. |
| 3.8 | May 20, 2026 | — | FR-DBT-007 — Initial customer outstanding debt: `initial_debt` field added to Customer. Owners can set a one-time opening balance when creating or editing a customer. `outstanding_debt` formula updated to `initial_debt + SUM(transaction debt_amounts) - SUM(debt_payments)`. `CustomerDebtHistory` response now includes `initial_debt` field; `CustomerDebtDetailPage` shows an amber "Saldo Awal Hutang" info row when `initial_debt > 0`. New EF migration `AddInitialDebtToCustomer`. |
| 3.7 | May 19, 2026 | — | FR-STK-016 — Auto-populate Transfer tab from vehicle stock: when the user selects a vehicle as the "Dari Lokasi", the item list is automatically pre-filled with all products currently stocked on that vehicle (using already-loaded stock levels data). Simple products populate with `quantity_total`; refillable products populate one row per status (filled / empty) with qty > 0. An info banner appears below the location selector. Switching to a warehouse resets the list to a single blank row. Pure frontend enhancement — no new API endpoints. |
| 3.6 | May 19, 2026 | — | Two improvements: (1) FR-STK-015 — Negative stock warning for Transfer tab: frontend checks transfer quantities against current stock levels at the source location; if any item would result in negative stock, a confirmation dialog (soft warning) is shown before submitting — user may still proceed; (2) FR-TXN-021 — Negative stock warning on transaction creation: same pattern applied in Langkah 3 "Kirim Transaksi"; frontend checks each cart item against stock levels at the selected location; applies to both direct creation and Kurir fulfillment flows. |
| 3.5 | May 19, 2026 | — | Three improvements: (1) FR-STK-014 — Stock movement Riwayat tab now shows customer name instead of empty destination for dispatch movements (backend includes `customer_name` from Transaction.Customer; `GET /api/stock/movements` response adds `customer_name` field); (2) FR-TXN-015 updated — Date filter is now shared across all tabs including Penugasan; `GET /api/assignments` accepts optional `date` query param (YYYY-MM-DD WIB); Penugasan tab uses the same `selectedDate` state as the transaction list; (3) FR-MST-005/006/007 — Aktifkan button added to Customer, Location, and Product management pages allowing reactivation of inactive records (Owner only; warehouses excluded). |
| 3.4 | May 19, 2026 | — | Three improvements: (1) FR-STK-014 — Stock movement dispatch shows customer name in route (from→customer); (2) FR-TXN-015 — `GET /api/assignments` date filter added; Penugasan tab gets its own date filter UI; (3) FR-MST-005/006/007 — Aktifkan (reactivation) button for Customer, Location, Product pages. |
| 3.3 | May 11, 2026 | — | Three changes: (1) FR-TXN-016–020 — Delivery assignment feature: Owner/Kasir create task assignments for Kurir (zero stock side effects); Penugasan tab added to Transactions page (Kurir defaults to this tab); 2-step assignment creation overlay (Step 1: select Kurir + Customer; Step 2: select products + notes); Kurir processes via fulfillment overlay → creates delivery transaction; cancel confirm dialog for assignments; `assignmentService.ts` + mock seed records added; (2) Stock tab permission changes — Kurir: levels + movements only; Kasir: levels + movements + transfer + production; FR-STK-011 (production) expanded from Owner-only to Owner + Kasir; (3) FR-STK-012 UI — purchase cost hidden for `vendor_exchange` movements from Kurir and Kasir roles in the Riwayat tab (purchase cost is owner-only business information; all other movement types unaffected). |
| 3.2 | May 10, 2026 | — | Four changes: (1) Route renamed from `/settings` to `/lainnya` throughout code and live spec; updated FR-SET-001, FR-PRF §5.4 UI logout note, FR-CSH-001 back button; (2) Lainnya bottom nav icon changed from gear (`SettingsIcon`) to 2×2 grid icon (`LainnyaIcon` — more appropriate for a "more/others" hub menu); (3) DebtPayments tabs restyled from underline to pill pattern matching StockPage/TransactionsPage convention; (4) Mock debt payment seed data added for 2026-05-10 (debt-4, debt-5, debt-6) so Riwayat tab shows data on default today filter. |
| 3.1 | May 10, 2026 | — | Four enhancements: (1) FR-SET-001 — Bottom nav item "Pengaturan" renamed to "Lainnya"; Settings hub page H1 title updated; frontend folder/files renamed from `Settings/*` to `Lainnya/*`; (2) FR-DBT-001–005 — DebtPayments page refactored into two tabs: "Hutang Aktif" (active customers with outstanding_debt > 0 sorted by debt desc, rows clickable to per-customer detail sub-page at `/debt-payments/:customerId` showing debt-creating transactions and standalone payments, back button returns to list, "+ Catat Pembayaran" button scoped to this tab) and "Riwayat" (standalone debt payment history with date filter, lazy-loaded on first open); Dashboard "Hutang Pelanggan" section rows now clickable navigating to `/debt-payments/:customerId`; new `GET /api/customers/{id}/debt-history` endpoint; (3) FR-CSH-001–004 — New Arus Kas (Cash Flow) page at `/cash-flow` (owner only), accessible from Lainnya hub; date filter (input + "Hari Ini" shortcut, default today WIB); four summary cards (Kas Masuk green, Kas Keluar red, Net Kas blue/red, Piutang Baru amber); entry list with three flow types: `cash_in` (green — from transaction paid_amount and standalone debt payments), `cash_out` (red — from stock purchase_cost), `new_debt` (amber — from unpaid transaction debt_amount, labelled "Piutang Baru"); new `GET /api/cash-flow` endpoint; new types `CashFlowEntry`, `CashFlowSummary`, `CashFlowType`, `CashFlowCategory`, `DebtTransaction`, `CustomerDebtHistory`. |
| 3.0 | May 10, 2026 | — | Three enhancements: (1) FR-STK-013 — Vendor Exchange tab upgraded to multi-product bulk input (mirrors FR-STK-004/005 Receive/Transfer pattern): shared Lokasi field, per-item product+quantities+cost card, add/remove rows, shared Catatan, Total Biaya Pembelian summary row, single submit; new bulk API `POST /api/stock/vendor-exchange/bulk`; (2) FR-DSH-008 — Recent transaction rows in Dashboard are now clickable and open a Detail Transaksi modal (same data model as Transactions page detail view); (3) FR-DSH-009 — New "Hutang Pelanggan" section below Transaksi Terkini in Dashboard listing active customers with outstanding debt > 0, sorted by debt descending; date-filter-independent (always current state, same as Stok Gudang); new `customer_debts` field added to `GET /api/dashboard` response; new `CustomerDebtSummary` type. |
| 2.9 | May 10, 2026 | — | Date filter added to transaction list and stock movement history: FR-TXN-015 (`GET /api/transactions` accepts optional `date` query param, YYYY-MM-DD WIB, defaults to today WIB); FR-STK-012 (same for `GET /api/stock/movements`). UI matches dashboard FR-DSH-006 pattern: date `<input type="date">` + conditional "Hari Ini" shortcut button, default = today WIB. Movements tab now lazy-loaded on first open (mirroring Kontainer tab pattern). Mock layer filters in-memory. Seed dates for tx-6, tx-7, mov-7–10 updated to 2026-05-10. |
| 2.8 | May 9, 2026 | — | Dashboard enhancements: FR-DSH-002 replaces `today_new_debt` with `today_debt_collected` (sum of DebtPayments today) and adds `previous_day_revenue` for revenue % delta; FR-DSH-007 upgraded to Chart.js interactive bar chart — each bar clickable to show inline detail panel (revenue, transaction count, purchase cost, avg per transaction for that day); `WeeklyChartEntry` extended with `transaction_count` and `purchase_cost` fields. ARCHITECTURE.md updated with chart.js + react-chartjs-2 in tech stack. |
| 2.7 | May 9, 2026 | — | Container loan concept clarification: FR-CON module rewritten with explicit quantity semantics (positive = filled delivered to customer; negative = empty returned by customer; net < 0 means we owe the customer); Kontainer tab now shows **both** positive-net (customer owes us) and negative-net (we owe customer) rows with distinct visual styling; transaction form Step 3 container-returns section title and hint text updated; transactionService mock now creates dispatch/receive StockMovements for every transaction; realistic exchange scenario mock data added (tx-6, tx-7). |
| 2.6 | May 9, 2026 | — | Transaction overhaul: removed `vendor_direct` type and `pending` status — all transactions created with `status = 'completed'`; Step 1 customer now optional for Kasir/Owner (anonymous sales); Tipe Transaksi and Lokasi Stok locked and auto-filled for Kurir/Kasir in Step 2; inline editable quantity input in Step 2; Step 3 shows customer outstanding debt in red, optional "Bayar Hutang Lama" field (creates DebtPayments record), and "Kembalian Kontainer" section per refillable product; cancel always auto-reverses stock and ContainerLoans; new FR-TXN-011–013 (refillable handling, anonymous sale, status model); new "Kontainer" tab in StockPage (Owner only) for standalone container return management (FR-CON-005). |
| 2.5 | May 9, 2026 | — | Stock UX enhancements: Transfer tab now shows a descriptive subtitle (FR-STK-005/006 UI). Receive tab (FR-STK-004) and Transfer tab (FR-STK-005/006) now support bulk multi-product input in a single submission. Shared location + shared note per batch; per-item purchase cost on Receive. New bulk API endpoints: `POST /api/stock/movements/bulk` and `POST /api/stock/transfer/bulk`. |
| 2.4 | May 7, 2026 | — | Stock module updates: kasir now has read-only levels tab access; kurir can access levels, movements, transfer, and vendor exchange tabs; levels display aggregated one-row-per-product with unit-based empty pool summary rows; new FR-STK-011 (in-house production refill); controlled vocabulary for product unit field (FR-PRD-002, VAL-PRD-005). |
| 2.3 | May 7, 2026 | — | Profile management module (FR-PRF): all roles can update own name and password via `PUT /api/profile`. New `/profile` frontend page; `/settings` hub for owner. Transaction Step 3 payment method defaults to `cash`. Bottom nav max 5 items per role; logout moved to `/settings` (owner) and `/profile` (kurir/kasir). |
| 2.2 | May 7, 2026 | — | Dashboard date filter (FR-DSH-006) and weekly revenue bar chart (FR-DSH-007). `GET /api/dashboard` accepts optional `date` query param (ISO 8601, defaults to today WIB); response includes `weekly_chart` array (7 days ending on selected date). Updated user stories, UI behavior, and API endpoint spec. |
| 2.1 | May 6, 2026 | — | Vendor exchange flow: owner/kurir takes empties to vendor, receives filled stock, records purchase cost. FR-STK-010, VAL-STK-008, dashboard purchase stat, permission matrix row. Relax FR-STK-005 (empty containers may be loaded), FR-STK-004 (receive targets any location), FR-LOC-002/VAL-LOC-003 (assigned_to: owner or kurir). |
| 2.0 | May 6, 2026 | — | Major domain expansion: 3 roles (owner/kurir/kasir), Locations/truck stock, container filled/empty tracking, 3 transaction types, defect write-off, container loans, partial payment + customer debt model. All screens mobile-first. |
| 1.1 | May 6, 2026 | — | Phone optional; all user-facing text in Bahasa Indonesia |
| 1.0 | May 6, 2026 | — | Initial draft, Phase 1 scope |

---

## 1. Introduction

### 1.1 Purpose
This document defines the functional requirements for the POS App Phase 1 build. It serves as the primary reference for development decisions, implementation details, and acceptance criteria.

### 1.2 Scope — Phase 1
- Authentication (login, token refresh, logout) — 3 roles: owner, kurir, kasir
- User management (owner only)
- Location management (warehouse + vehicles/trucks)
- Product management — simple vs. refillable categories
- Customer management with per-customer pricing
- Stock management: receive, transfer (truck loading/return), defect write-off, computed per-location levels
- Vendor exchange: owner/kurir takes empties to vendor, receives filled stock, records purchase cost
- Transactions: delivery (kurir), counter sale (kasir); customer optional for Kasir/Owner (anonymous walk-in sales)
- Partial payment + customer debt model; old debt optionally settled inline at Step 3 or via standalone DebtPayments
- Container loan tracking during transaction flow (Step 3 container return) and standalone via StockPage Kontainer tab
- All transactions created with `status = 'completed'` — no pending state
- Owner dashboard (summary + polling)
- PWA home-screen install (manifest + service worker via Vite plugin)

### 1.3 Out of Scope (Phase 1)
- **QRIS / payment gateway integration** — Phase 2 (Midtrans / Xendit)
- **Offline transaction drafting and sync** — Phase 3
- **Mobile app (React Native / Flutter)** — Phase 3
- **Transaction export to Excel / PDF** — deferred
- **Multi-branch support** — deferred
- **Structured logging (Serilog)** — Phase 2
- **Individual container serial tracking** — deferred (count-only in Phase 1)

### 1.4 Related Documents
- [ARCHITECTURE.md](ARCHITECTURE.md) — tech stack, domain model, API endpoints, security, deployment
- [DESIGN.md](DESIGN.md) — design tokens, component styles, typography, color system

### 1.5 Versioning Policy

The project carries **two independent version numbers**. They answer different questions, live in different places, and follow different bump rules.

| # | Name | Where it lives | Question it answers |
|---|---|---|---|
| 1 | **Spec Version** | Header of this document (`Spec Version`) and the Revision History above | *Which revision of the specification is this?* |
| 2 | **App Version** | `package.json` `"version"`, `Pos.Api.csproj` `<Version>`, `GET /api/health`, and the in-app footer (login screen, `/profile`, `/lainnya`) | *Which release of the software is running?* |

**Spec Version** follows this document's own revision trail (`5.13`, `5.14`, …). It is bumped for **every documented change** — including clarifications and frontend-only tweaks that ship no new release. A major bump (`6.0`) is reserved for a phase boundary: the Phase 1 go-live freeze, or the start of Phase 2 (QRIS gateway integration).

**App Version** is a hand-maintained semantic version declared in `package.json` and mirrored in `Pos.Api.csproj`:

| Segment | Bumped when | Example |
|---|---|---|
| MAJOR | A phase boundary, or a change that breaks existing data or clients | Phase 2 QRIS gateway → `2.0.0` |
| MINOR | A new requirement or feature module ships to users | FR-CSH-006 operational expenses → `1.1.0` |
| PATCH | Bug fixes, copy/label changes, and UX refinements | `1.0.1` |

Build identity is tracked separately from the App Version. CI builds append the short commit SHA and render it as `1.0.0+abc1234`; local dev builds show the bare version. The Docker image tag `ghcr.io/christianj27/pos-api:1.0.<run_number>` is a **build counter**, not the App Version — `Project/main.bicep` pins it per deployment.

**Mapping** (current release):

| App Version | Spec Version | Date | Scope |
|---|---|---|---|
| 1.5.0-settlement | 5.20 | December 24, 2026 | Pre-release build of `feature/settlement` (not yet on master) — Daily Settlement / Tutup Kas (FR-STL-001–013) plus kurir/kasir expenses on the Tutup Kas page (FR-STL-014); supersedes `1.4.0-settlement` |
| 1.3.1 | 5.19 | December 16, 2026 | Security patch — frontend dependency updates (`vite` 8.4.4 and transitive packages); no functional change |
| 1.3.0 | 5.17 | December 11, 2026 | Empty containers without a sale & container history (FR-CON-008–011) — kurir/kasir record container returns from the transaction overlay, anonymous sales record empty stock, per-customer container history |
| 1.2.0 | 5.16 | October 10, 2026 | Bulk custom pricing adjustment (FR-CST-012) — apply a fixed ± amount to every selected customer's custom price for one product |
| 1.1.0 | 5.14 | September 21, 2026 | Daily Settlement / Tutup Kas (FR-STL-001–012) — per-user daily close with owner approval, two gates, Selisih Kas, payment attribution |
| 1.0.0 | 5.12 | September 16, 2026 | Phase 1 feature-complete — app version declared and surfaced in the UI, `/api/health`, and the docs |

> **Maintenance note:** the Revision History table above keeps its **four columns**. Do not add an App Version column to it — each row must contain exactly five `|` characters (four columns) or the markdown table breaks. Record every new release in the mapping table in this section instead.

---

## 2. System Overview

The POS App is a web-based point of sale system for a single-store MSMe selling bottled water and cylinder gas. All users (Owner, Kurir, Kasir) access the system via mobile browser as their primary device.

### 2.1 User Roles

| Role | Responsibilities |
|---|---|
| **Owner** | Full access: dashboard, stock, locations, customers, users, all transactions, debt, container loans |
| **Kurir** | Truck loading/return, vendor exchange runs, delivery transactions on-site, partial payment collection |
| **Kasir** | Counter sales at warehouse, partial payment collection |

### 2.2 Product Categories

| Category | Description | Examples |
|---|---|---|
| `simple` | No container; standard in/out stock | Karton air cup |
| `refillable` | Has empty/filled state; containers circulate | Galon air (self-produced), tabung gas (purchased from vendor) |

For `refillable` products, stock is tracked separately as **filled** count and **empty** count per location.

### 2.3 Transaction Types

| Type | Who creates | Stock source |
|---|---|---|
| `delivery` | Owner / Kurir | From assigned truck/vehicle (kurir: auto-assigned vehicle; owner: selects any active vehicle) |
| `counter` | Owner / Kasir | From warehouse |

### 2.4 Authentication Model
- Access token: JWT (HS256), 60-minute expiry, stored in React memory (not localStorage)
- Refresh token: 7-day expiry, stored in HttpOnly Secure SameSite=Strict cookie
- All API routes (except `POST /api/auth/login` and `POST /api/auth/refresh`) require a valid access token

---

## 3. Functional Requirements

Requirements: `FR-[MODULE]-[NNN]`. Validation rules: `VAL-[MODULE]-[NNN]`. Each module includes role access, user stories, functional specs, validation rules, and UI behavior.

---

## 4. Module: Authentication (FR-AUTH)

**Accessible by:** All roles (login page — unauthenticated)

### 4.1 User Stories

- As any user, I want to log in with my username and password so I can access the system.
- As any user, I want my session to automatically extend while I am active within 7 days.
- As any user, I want to log out so my session is securely ended.

### 4.2 Functional Requirements

**FR-AUTH-001 — Login**
The system shall accept a `username` and `password` and, upon valid credentials, return a JWT access token and set a refresh token in an HttpOnly cookie.

**FR-AUTH-002 — Role-based redirect after login**
After successful login, the system shall redirect:
- Owner → `/dashboard`
- Kurir → `/transactions`
- Kasir → `/transactions`

**FR-AUTH-003 — Failed login handling**
The system shall return a generic error message `"Username atau kata sandi salah."` for any failed login attempt. It shall not distinguish between unknown username and wrong password.

**FR-AUTH-004 — Rate limiting**
The system shall limit login attempts to a maximum of **10 per IP address per 15-minute window**. On exceeding this limit, the API returns HTTP 429 and the UI displays: `"Terlalu banyak percobaan login. Silakan tunggu 15 menit dan coba lagi."`

**FR-AUTH-005 — Token refresh**
The system shall silently refresh the access token using the HttpOnly refresh token cookie. The frontend Axios interceptor handles this automatically on 401 responses.

**FR-AUTH-006 — Logout**
On logout, the system shall:
1. Call `POST /api/auth/logout` to mark the refresh token as revoked in the database
2. Clear the access token from React memory
3. Redirect the user to the login page

**FR-AUTH-007 — Expired or revoked session**
If the refresh attempt fails (revoked or expired), the system shall redirect to the login page with the message: `"Sesi Anda telah berakhir. Silakan masuk kembali."`

**FR-AUTH-008 — Already authenticated**
If an authenticated user navigates to `/login`, they shall be redirected to their role-appropriate default page.

### 4.3 Validation Rules

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-AUTH-001 | `username` | Required | `"Username wajib diisi."` |
| VAL-AUTH-002 | `password` | Required | `"Kata sandi wajib diisi."` |

### 4.4 UI Behavior

- Login form: username input + password input (show/hide toggle) + tombol "Masuk"
- Button shows loading spinner while request is in-flight; disabled during request
- On success: redirect (no toast)
- On failure: pesan error inline di bawah form (bukan toast)
- On rate limit: pesan error inline yang sama dengan pesan batas percobaan

---

## 5. Module: Profile Management (FR-PRF)

**Accessible by:** All roles

### 5.1 User Stories

- As any user, I want to view my own name, username, and role so I know which account I am using.
- As any user, I want to update my display name so it reflects my real name.
- As any user, I want to change my own password to keep my account secure.

### 5.2 Functional Requirements

**FR-PRF-001 — View own profile**
The system shall allow any authenticated user to view their own profile: name, username, and role. The profile is read-only except for the fields covered by FR-PRF-002 and FR-PRF-003.

**FR-PRF-002 — Update own name**
All roles can update their own display name via `PUT /api/profile`. The new name is immediately reflected in the UI header.

**FR-PRF-003 — Update own password**
All roles can change their own password via `PUT /api/profile`. The request must include `current_password` (for verification) and `new_password`. If `current_password` does not match, the API returns HTTP 400.

**FR-PRF-004 — Cannot change own role or username via profile**
The profile endpoint does not allow changing `role` or `username`. These are managed by the Owner via FR-USR. Any fields included in the request body other than `name`, `current_password`, and `new_password` are ignored.

### 5.3 Validation Rules

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-PRF-001 | `name` | Required, max 100 chars | `"Nama wajib diisi."` / `"Nama tidak boleh lebih dari 100 karakter."` |
| VAL-PRF-002 | `current_password` | Required when `new_password` is provided | `"Kata sandi saat ini wajib diisi."` |
| VAL-PRF-003 | `current_password` | Must match the user's current hashed password | `"Kata sandi saat ini tidak sesuai."` |
| VAL-PRF-004 | `new_password` | Min 8 chars when provided | `"Kata sandi baru minimal 8 karakter."` |

### 5.4 UI Behavior

- **Profile page (`/profile`) — all roles:**
  - Info section (read-only): nama, username, role badge
  - Edit nama form: current name pre-filled, Save button
  - Ganti kata sandi form: kata sandi saat ini input + kata sandi baru input (show/hide toggle) + konfirmasi kata sandi baru input; Save button
  - Tombol "Keluar" (Logout) — for kurir and kasir only (owner logs out from `/lainnya`)
- **Lainnya page (`/lainnya`) — owner only:**
  - Navigation hub grid: Pengguna, Produk, Lokasi, Hutang, Profil cards
  - Tombol "Keluar" (Logout) as a destructive action card
- **Success:** Toast `"Profil berhasil diperbarui."` / `"Kata sandi berhasil diubah."`
- **Error:** Inline error under the affected field

---

## 6. Module: User Management (FR-USR)

**Accessible by:** Owner only

### 5.1 User Stories

- As an Owner, I want to create accounts for kurir and kasir so they can log into the system.
- As an Owner, I want to edit a user's details or reset their password.
- As an Owner, I want to deactivate a user without deleting their transaction history.
- As an Owner, I want to see a list of all users.

### 5.2 Functional Requirements

**FR-USR-001 — User list**
The system shall display all users (active and inactive) with: name, username, role, active status, created date.

**FR-USR-002 — Create user**
The system shall allow the Owner to create a user with: name, username, password, and role (`owner`, `kurir`, or `kasir`).

**FR-USR-003 — Edit user**
The system shall allow the Owner to edit a user's name, username, and role. Password can be reset by providing a new value (optional on edit — blank = keep current).

**FR-USR-004 — Deactivate / reactivate user**
Soft-delete via `is_active = false`. A deactivated user cannot log in. Reactivation via `PUT /api/users/{id}`.

**FR-USR-005 — Prevent self-deactivation**
The deactivate action is hidden/disabled for the currently logged-in user.

**FR-USR-006 — Username uniqueness**
The system shall reject a username already taken by any user (active or inactive).

### 5.3 Validation Rules

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-USR-001 | `name` | Required, max 100 chars | `"Nama wajib diisi."` / `"Nama tidak boleh lebih dari 100 karakter."` |
| VAL-USR-002 | `username` | Required, max 50 chars, alphanumeric + underscore | `"Username wajib diisi."` / `"Username tidak boleh lebih dari 50 karakter."` / `"Username hanya boleh berisi huruf, angka, dan garis bawah."` |
| VAL-USR-003 | `username` | Unique | `"Username ini sudah digunakan."` |
| VAL-USR-004 | `password` | Required on create, min 8 chars | `"Kata sandi wajib diisi."` / `"Kata sandi minimal 8 karakter."` |
| VAL-USR-005 | `role` | Required, must be `owner`, `kurir`, or `kasir` | `"Peran wajib dipilih."` |

### 5.4 UI Behavior

- **List page:** Table — Nama, Username, Peran, Status (Aktif/Tidak Aktif badge), Dibuat, Aksi (Edit, Nonaktifkan/Aktifkan)
- **Create/Edit:** Modal form
- **Deactivate:** Dialog — `"Nonaktifkan [nama]? Mereka tidak akan bisa login lagi."`
- **Empty state:** `"Belum ada pengguna. Buat pengguna pertama untuk memulai."`
- **Inactive users:** Muted styling; badge "Tidak Aktif"
- **Notifikasi Toast:** Berhasil buat → `"Pengguna berhasil dibuat."` · Berhasil ubah → `"Pengguna berhasil diperbarui."` · Nonaktifkan → `"Pengguna berhasil dinonaktifkan."` · Aktifkan kembali → `"Pengguna berhasil diaktifkan kembali."` · Gagal → `"Terjadi kesalahan. Silakan coba lagi."`

---

## 6. Module: Location Management (FR-LOC)

**Accessible by:** Owner (full); Kurir (read own vehicle)

### 6.1 User Stories

- As an Owner, I want to register warehouse and each truck as locations so stock can be tracked per location.
- As an Owner, I want to assign a truck to a specific kurir.
- As a Kurir, I want to see my assigned truck so I know which vehicle's stock I'm working with.

### 6.2 Functional Requirements

**FR-LOC-001 — Location list**
The system shall display all locations with: name, type (Gudang/Kendaraan), assigned kurir (for vehicles), active status.

**FR-LOC-002 — Create location**
The system shall allow the Owner to create a location with: name, type (`warehouse` or `vehicle`), and assigned user (required if type is `vehicle`; must be an active owner or kurir).

**FR-LOC-003 — Edit location**
The system shall allow the Owner to edit name and assigned kurir. Type cannot be changed after creation.

**FR-LOC-004 — Deactivate location**
Soft-delete vehicles that are no longer in use. The warehouse location cannot be deactivated. Active vehicles are required for truck loading (FR-STK-005).

**FR-LOC-005 — Kurir sees own vehicle**
A kurir can read their own assigned vehicle location. They cannot see other vehicles or warehouse details.

### 6.3 Validation Rules

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-LOC-001 | `name` | Required, max 100 chars | `"Nama lokasi wajib diisi."` |
| VAL-LOC-002 | `type` | Required, `warehouse` or `vehicle` | `"Tipe lokasi wajib dipilih."` |
| VAL-LOC-003 | `assigned_to` | Required when `type = vehicle`, must be an active user (owner or kurir) | `"Pengguna wajib dipilih untuk kendaraan."` |

### 6.4 UI Behavior

- **List page:** Table — Nama, Tipe (badge: Gudang/Kendaraan), Kurir, Status, Aksi
- **Create/Edit:** Modal form; assigned kurir dropdown only appears when type = Kendaraan
- **Deactivate:** Dialog — `"Nonaktifkan [nama]? Kendaraan ini tidak akan bisa digunakan untuk memuat barang."`
- **Empty state:** `"Belum ada lokasi. Tambahkan gudang atau kendaraan."`
- **Notifikasi Toast:** Berhasil buat → `"Lokasi berhasil dibuat."` · Berhasil ubah → `"Lokasi berhasil diperbarui."` · Nonaktifkan → `"Lokasi berhasil dinonaktifkan."` · Gagal → `"Terjadi kesalahan. Silakan coba lagi."`

---

## 7. Module: Product Management (FR-PRD)

**Accessible by:** Owner (write); all roles (read — used in transaction and stock forms)

### 7.1 User Stories

- As an Owner, I want to add products with the correct category (simple or refillable) so stock tracking is accurate.
- As an Owner, I want to edit product details when pricing or naming changes.
- As an Owner, I want to deactivate a product so it no longer appears in forms for staff.
- As Kurir/Kasir, I want to see only active products when creating a transaction.

### 7.2 Functional Requirements

**FR-PRD-001 — Product list**
The system shall display all products with: name, category, production type, type (air/gas), unit, base price, active status.

**FR-PRD-002 — Create product**
The system shall allow the Owner to create a product with: name, category (`simple` / `refillable`), production_type (`purchased` / `selfproduced`, only for `refillable`), type (`air` / `gas`), unit (selected from controlled vocabulary — see VAL-PRD-005), and base price.

**FR-PRD-003 — Edit product**
The system shall allow the Owner to edit any product field. Editing base price does not affect historical transaction records (price is snapshotted). Editing base price does not change customer custom prices automatically; when the base price changes and at least one active customer has a custom price for the product, the UI offers to apply the same difference through the bulk adjustment of FR-CST-012.

**FR-PRD-004 — Deactivate product**
Soft-delete (`is_active = false`). Inactive products are hidden from staff forms but remain in Owner's management list.

**FR-PRD-005 — Product pricing in transactions**
Effective unit price = `CustomerPricing.custom_price` (if exists for the customer) otherwise `Products.base_price`.

### 7.3 Validation Rules

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-PRD-001 | `name` | Required, max 100 chars | `"Nama produk wajib diisi."` / `"Nama produk tidak boleh lebih dari 100 karakter."` |
| VAL-PRD-002 | `category` | Required, `simple` or `refillable` | `"Kategori produk wajib dipilih."` |
| VAL-PRD-003 | `production_type` | Required when `category = refillable`; `purchased` or `selfproduced` | `"Tipe produksi wajib dipilih untuk produk refillable."` |
| VAL-PRD-004 | `type` | Required, `air` or `gas` | `"Jenis produk wajib dipilih."` |
| VAL-PRD-005 | `unit` | Required; must be one of the controlled vocabulary values: `galon`, `tabung 3kg`, `tabung 12kg`, `karton`, `dus`, `cup`, `botol`, `pcs` | `"Satuan wajib dipilih."` / `"Satuan tidak valid."` |
| VAL-PRD-006 | `base_price` | Required, positive, max 15 digits with 2 dp | `"Harga dasar wajib diisi."` / `"Harga dasar harus berupa angka positif."` |

### 7.4 UI Behavior

- **List page:** Table — Nama, Kategori (badge: Sederhana/Refillable), Tipe (Air/Gas), Satuan, Harga Dasar, Status, Aksi
- **Create/Edit:** Modal form; production type field appears only when category = Refillable
- **Deactivate:** Dialog — `"Nonaktifkan [nama]? Produk tidak akan muncul di formulir baru."`
- **Empty state:** `"Belum ada produk. Tambahkan produk air atau gas pertama Anda."`
- **Notifikasi Toast:** Berhasil buat → `"Produk berhasil dibuat."` · Berhasil ubah → `"Produk berhasil diperbarui."` · Nonaktifkan → `"Produk berhasil dinonaktifkan."` · Gagal → `"Terjadi kesalahan. Silakan coba lagi."`

---

## 8. Module: Customer Management (FR-CST)

**Accessible by:** Owner (write, pricing); all roles (read — used in transaction form)

### 8.1 User Stories

- As any staff, I want to register customers with name, phone, and address.
- As an Owner, I want to set custom prices per product for specific customers.
- As an Owner, when a product's price changes, I want to shift every customer's custom price for that product by the same amount at once instead of editing customers one by one.
- As any staff, I want to deactivate inactive customers.
- As Kurir/Kasir, I want to select a customer when creating a transaction.
- As any staff, I want to see a customer's stock movement for a day, week, month, year or a custom range so I can verify what I delivered and which containers they returned.

### 8.2 Functional Requirements

**FR-CST-001 — Customer list**
Display all **active** customers (see FR-CST-010) with: name, phone, address (truncated). Because soft-deleted customers are never listed, the list renders no active/inactive status badge and no muted styling — only the "Konfidensial" badge appears (owner view, FR-CST-008).

**FR-CST-002 — Create customer**
Owner creates customer with: name, phone (optional), address (optional).

**FR-CST-003 — Edit customer**
Owner edits name, phone, address.

**FR-CST-004 — Hapus pelanggan (soft delete)**
The system shall allow a customer to be **deleted** from the customer list via the "Hapus" action on the customer card. Deletion is implemented as a **soft delete**: `DELETE /api/customers/{id}` sets `is_active = false` and returns `204 No Content`. The row is **retained** so that historical transactions, debt history (`GET /api/customers/{id}/debt-history`), container-loan balances, and customer pricing all remain intact.
- Deleted customers no longer appear in the customer list (FR-CST-001 / FR-CST-010) nor in any customer picker: transaction Step 1 (FR-TXN-001), assignment creation (FR-TXN-016), the Kontainer Manual form (FR-CON-006), and the debt payment form (FR-DBT-006).
- There is **no UI to reactivate** a deleted customer — the previous "Aktifkan" action is removed; restoring a deleted customer is a database-level operation.
- If the customer still has `outstanding_debt > 0`, the confirmation dialog surfaces a warning showing the outstanding amount before the delete proceeds; the delete is still permitted (deleting a customer does not clear their debt).

**FR-CST-005 — Custom pricing**
Via `GET /PUT /api/customers/{id}/pricing`. Custom price overrides base price when that customer is selected in a transaction.

**FR-CST-006 — Custom pricing display**
Pricing UI shows all active products with: product name, base price, optional custom price input (blank = use base price).

**FR-CST-007 — Pricing resolution**
`CustomerPricing.custom_price` (if exists) → `Products.base_price`. Resolved at API when transaction form loads. Stored as `TransactionItems.unit_price` at creation.

**FR-CST-008 — Konfidensial Pelanggan**
Owner dapat menandai pelanggan sebagai **konfidensial** melalui checkbox "Konfidensial" di form buat/edit pelanggan. Pelanggan konfidensial:
- Hanya terlihat oleh role `owner` di halaman Pelanggan dan di pemilih pelanggan Langkah 1 `TransactionsPage`.
- Tidak muncul dalam respons `GET /api/customers` untuk role kasir dan kurir (filter server-side).
- Mendapatkan badge "Konfidensial" (pink) pada kartu pelanggan di tampilan owner.
- Tetap dapat diakses melalui endpoint owner-only (`/debt-history`, `/pricing`, `/container-loans`, dll.) tanpa perubahan.
- Kasir tidak dapat mengubah status konfidensial meskipun mengakses endpoint PUT — nilai `is_confidential` diabaikan untuk non-owner.

**FR-CST-009 — Pencarian Pelanggan**
Halaman Pelanggan (`CustomersPage`) menyediakan input pencarian di atas daftar pelanggan untuk memfilter berdasarkan **nama** (case-insensitive) dan **nomor telepon** (substring) — perilaku yang sama seperti pemilih pelanggan pada FR-TXN-001 Langkah 1.
- Filter diterapkan **client-side** terhadap daftar pelanggan yang sudah dimuat (sudah ter-scope role mengikuti FR-CST-008); endpoint `GET /api/customers` tidak berubah.
- Placeholder input: `"Cari nama atau nomor HP..."`.
- Pencarian berlaku untuk seluruh pelanggan yang ditampilkan — yaitu pelanggan **aktif** saja (FR-CST-010).
- Input pencarian hanya dirender ketika daftar pelanggan tidak kosong.
- Jika tidak ada pelanggan yang cocok, tampilkan empty state `"Tidak ada pelanggan yang ditemukan."`
- Tanpa perubahan backend/API.

**FR-CST-010 — Daftar pelanggan hanya menampilkan pelanggan aktif**
`GET /api/customers` shall return **only customers with `is_active = true`** by default. The `active_only` query parameter defaults to `true`; passing `active_only = false` includes soft-deleted customers (retained records). This applies to every role (owner, kasir, kurir) and composes with the confidential filter of FR-CST-008.
- The frontend customer list (`CustomersPage`) therefore renders active customers only, and the `Aktif` / `Tidak Aktif` status badge plus the muted inactive-card styling are removed.
- Every other consumer of the customer list (transaction Step 1 picker, assignment creation, Kontainer Manual form, debt payment form) already operates on active customers only.
- Backend: `CustomerService.GetAllAsync(bool activeOnly = true, string? userRole = null)`; `CustomersController.GetAll([FromQuery] bool activeOnly = true)`.

**FR-CST-011 — Pergerakan Stok per Pelanggan (modal)**
Every customer card gains a **"Pergerakan Stok"** action that opens a read-only modal titled `"Pergerakan Stok — {customerName}"` showing that customer's movement summary for a period, following the Dashboard "Pergerakan Stok" section (FR-DSH-012) but scoped to a single customer.

- **Access:** all roles (the Customers page is all-roles); the endpoint is available to any authenticated staff member.
- **Anchor date picker (inside the modal):** a **Tanggal** input (`<input type="date">`, default = today WIB, `max` = today) anchors the Harian / Mingguan / Bulanan / Tahunan presets. The Customers page itself gains **no** date filter, and the modal's dates never affect the customer list.
- **Period control (inside the modal):** pill tabs **Harian, Mingguan, Bulanan, Tahunan, Kustom** exposed through `aria-pressed`, resolved with the same rules and messages as FR-DSH-012. Selecting **Kustom** pre-fills both inputs from the range currently in effect; the **Dari**/**Sampai** inputs are capped at today. The resolved range is always rendered as a caption under the tabs (`18 Sep 2026`, `14 – 20 Sep 2026`, `September 2026`, `2026`); an incomplete, inverted or future-dated custom range issues **no request** and replaces the caption with its validation message.
- **Ownership of movements:** `StockMovement` has no customer column, so a movement belongs to the customer through `StockMovement.TransactionId` → `Transaction.CustomerId`, or — for a movement without a transaction — through `StockMovement.ContainerLoanId` → `ContainerLoan.CustomerId` (FR-CON-011). This makes the empties of a return without a sale (FR-CON-008, `receive`/`empty`) count as **Dikembalikan**. Movements with neither link (e.g. vendor receives) are **not** part of this summary, and owner manual container loans (`movement_type = 'adjustment'`, FR-CON-006) are attributed but never counted as Terjual or Dikembalikan — a deliberate difference from the container-loan ledger of FR-CON (see FR-CON-010 for the full ledger).
- **Metrics per product:**
  - **Terjual:** `dispatch` movements — refillable products count `container_status = 'filled'` only; simple products count every dispatch quantity.
  - **Dikembalikan:** inbound **empty**-container movements (`movement_type = 'receive'` and `container_status = 'empty'`), i.e. the empties the customer handed back. This replaces FR-DSH-012's "Diterima", which is structurally `0` for a single customer on refillable products.
  - Cancelled movements (`is_reversed = true` or `is_reversal = true`) are excluded, and products with both totals `0` are omitted.
- **Ordering:** products by name ascending; staff rows by `Terjual` descending, then staff name.
- **Per-staff breakdown (accordion):** tapping a product row expands it **in place** (no nested modal) into a `Staf` / `Terjual` / `Dikembalikan` table grouped by the movement's creator, using `—` for a zero value and `"Tidak ada rincian staf."` when there is nothing to show. Only one product row is expanded at a time, and switching the period collapses it.
- **Refresh:** the modal loads when it opens and whenever the period, anchor date or custom bounds change; it does **not** poll.
- **Empty states:** `"Tidak ada pergerakan stok pada tanggal ini."` for Harian and `"Tidak ada pergerakan stok pada periode ini."` for every other period; failure row `"Gagal memuat pergerakan stok."`
- **Backend:** `GET /api/customers/{id}/stock-summary` with `period` (`day` | `week` | `month` | `year` | `custom`), `date` (anchor; defaults to today WIB) and `start_date` plus `end_date` (both required for `custom`; an omitted `period` with both bounds supplied is treated as `custom`). Response: `{ customer_id, customer_name, period, start_date, end_date, items[] }` where `items` is `[{ product_id, product_name, product_unit, product_category, total_sold, total_returned, staff[] }]` and `staff` is `[{ staff_id, staff_name, sold, returned }]`. Invalid input returns `400` with the shared `StockPeriodRange` message; an unknown customer returns `404`. Implemented by `CustomerService.GetStockSummaryAsync`, reusing `StockPeriodRange.TryResolve`.
- No new table, no migration and no `VAL-CST-` rule — the period messages are the shared FR-DSH-012 ones.

**FR-CST-012 — Penyesuaian Harga Khusus Massal (bulk custom pricing adjustment)**
The Owner can shift the custom price of **one product** for many customers at once by a **fixed signed amount** (e.g. `+1500` or `-500`), instead of editing each customer's pricing (FR-CST-005) one by one.

- **Access:** owner only (same as FR-CST-005 writes).
- **Entry point 1 — after a base price change (Produk page):** when the Owner saves a product (FR-PRD-003) whose `base_price` changed, and at least one active customer has a custom price for that product, the adjustment modal opens automatically with the product **locked** and the amount prefilled with `new base_price − old base_price`. The product update is already saved; the Owner may apply the adjustment or skip it ("Lewati").
- **Entry point 2 — standalone (Pelanggan page):** an owner-only **"Sesuaikan Harga Khusus"** button above the customer list opens the same modal with a product dropdown (active products) and an empty amount field.
- **Amount:** a Rupiah amount with a **+ (Naikkan) / − (Turunkan)** toggle. Only fixed amounts are supported (no percentage, no set-to-value).
- **Preview & scope:** the modal lists every **active** customer (`is_active = true`, confidential customers included with their badge) that has a `CustomerPricing` row for the product, sorted by name, showing `custom_price lama → custom_price baru`. Each row has a checkbox, all ticked by default, plus "Pilih semua". Rows whose new price would be ≤ 0 are highlighted. Customers without a custom price for the product are not affected (they keep following `base_price`). Empty state: `"Belum ada pelanggan dengan harga khusus untuk produk ini."`
- **Apply:** button `"Terapkan ke N pelanggan"`. The server re-reads the current custom prices, adds the amount to each selected customer's override and saves all rows in **one** `SaveChanges` — all or nothing. Success toast: `"Harga khusus {N} pelanggan berhasil diperbarui."`
- **Rules:** product must exist and be active; amount ≠ 0 (VAL-CST-005); at least one customer selected (VAL-CST-006); every selected customer must be active and have a custom price for the product; every resulting price must be > 0 (VAL-CST-007). Any violation rejects the whole request and changes nothing.
- **History:** past transactions are unaffected (`TransactionItems.unit_price` is a snapshot, FR-CST-007).
- **Backend:** `GET /api/customers/pricing?product_id=` → `{ product_id, product_name, unit, base_price, items: [{ customer_id, customer_name, is_confidential, custom_price }] }` (`404` for an unknown product); `POST /api/customers/pricing/bulk-adjust` with `{ product_id, amount, customer_ids[] }` → `{ updated_count, items: [{ customer_id, customer_name, old_price, new_price }] }` (`400` with a message on any rule violation). Implemented by `CustomerService.GetPricingByProductAsync` and `CustomerService.BulkAdjustPricingAsync`. No new table and no migration.

### 8.3 Validation Rules

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-CST-001 | `name` | Required, max 100 chars | `"Nama pelanggan wajib diisi."` / `"Nama tidak boleh lebih dari 100 karakter."` |
| VAL-CST-002 | `phone` | Optional; if provided: max 20 chars, digits/spaces/+/- only | `"Nomor telepon tidak boleh lebih dari 20 karakter."` / `"Nomor telepon mengandung karakter yang tidak valid."` |
| VAL-CST-003 | `address` | Optional, max 500 chars | `"Alamat tidak boleh lebih dari 500 karakter."` |
| VAL-CST-004 | `custom_price` | Optional; if provided: positive, max 15 digits with 2 dp | `"Harga khusus harus berupa angka positif."` |
| VAL-CST-005 | `amount` (bulk adjust, FR-CST-012) | Required, ≠ 0, max 15 digits with 2 dp | `"Nominal penyesuaian tidak boleh nol."` |
| VAL-CST-006 | `customer_ids` (bulk adjust) | At least one customer | `"Pilih minimal satu pelanggan."` |
| VAL-CST-007 | resulting `custom_price` (bulk adjust) | Must stay > 0 for every selected customer | `"Harga khusus {nama pelanggan} akan menjadi Rp 0 atau kurang."` |

### 8.4 UI Behavior

- **List page:** Search input (`"Cari nama atau nomor HP..."`) di atas daftar — memfilter berdasarkan nama (case-insensitive) atau nomor telepon (lihat FR-CST-009); hanya pelanggan **aktif** yang dimuat (FR-CST-010), sehingga tidak ada badge status dan tidak ada kartu yang diredupkan; Table — Nama, Telepon, Alamat, Aksi (Edit, Pergerakan Stok, Harga Khusus, Hapus)
- **Pergerakan Stok modal (FR-CST-011, all roles):** tombol **"Pergerakan Stok"** pada setiap kartu pelanggan membuka modal `"Pergerakan Stok — {nama}"` (ukuran `lg`) berisi date picker **Tanggal** (default hari ini WIB), pill **Harian / Mingguan / Bulanan / Tahunan / Kustom**, keterangan rentang terpilih (atau pesan validasi berwarna danger selama rentang kustom belum valid), dan daftar produk. Setiap baris menampilkan nama + satuan (kiri) serta chip merah **"Terjual N"** dan chip hijau **"Dikembalikan N"** (kanan; sebuah chip hanya dirender bila nilainya > 0), dengan chevron yang berotasi 90° saat dibuka. Baris dapat diketuk — atau diaktifkan dengan Enter/Space — untuk membuka rincian per staf secara akordeon di dalam modal yang sama. Di bawah daftar produk terdapat bagian **"Riwayat Kontainer"** (FR-CON-010) untuk periode yang sama. Modal ditutup lewat tombol **Tutup**, tombol ✕, klik overlay, atau Esc.
- **Pricing page:** Sub-page — satu baris per produk aktif dengan input harga khusus opsional
- **Penyesuaian Harga Khusus Massal (FR-CST-012, owner only):** tombol **"Sesuaikan Harga Khusus"** di atas daftar membuka modal `"Sesuaikan Harga Khusus"` (ukuran `lg`) berisi dropdown produk, toggle **+ Naikkan / − Turunkan**, input nominal (Rp), dan daftar pratinjau pelanggan berharga khusus dengan checkbox (harga lama → baru; baris ≤ 0 ditandai merah). Modal yang sama terbuka otomatis dari halaman Produk setelah harga dasar berubah, dengan produk terkunci dan nominal terisi selisih harga; tombol batal berlabel **"Lewati"**.
- **Hapus:** Dialog — `"Hapus [nama]? Pelanggan ini akan dihapus dari daftar dan formulir transaksi."` Bila pelanggan masih memiliki hutang (`outstanding_debt > 0`), dialog menambahkan peringatan: `"⚠ Pelanggan ini masih memiliki hutang Rp X. Menghapus pelanggan tidak menghapus hutangnya."` Penghapusan tetap diizinkan.
- **Empty state (list):** `"Belum ada pelanggan. Tambahkan pelanggan pertama Anda."`
- **Empty state (search):** `"Tidak ada pelanggan yang ditemukan."`
- **Empty state (pricing):** `"Tidak ada produk aktif untuk dikonfigurasi harganya."`
- **Notifikasi Toast:** Berhasil buat → `"Pelanggan berhasil dibuat."` · Berhasil ubah → `"Pelanggan berhasil diperbarui."` · Hapus → `"Pelanggan berhasil dihapus."` · Simpan harga khusus → `"Harga khusus berhasil disimpan."` · Gagal → `"Terjadi kesalahan. Silakan coba lagi."`

---

## 9. Module: Stock Management (FR-STK)

**Accessible by:** Owner (full); Kurir (levels, movements, transfer, vendor exchange); Kasir (levels — read-only)

### 9.1 User Stories

- As an Owner, I want to receive stock into the warehouse (from vendor or own production) with filled/empty count.
- As an Owner, I want to load a kurir's truck from warehouse stock before their departure.
- As a Kurir, I want to record my truck return: empties brought back, unsold filled items returned to warehouse.
- As an Owner, I want to write off defective items (leaking gas, damaged jug) with a note.
- As an Owner, I want to see current stock per location (warehouse and each truck), split by filled/empty for refillable products, with a summary row showing total empty containers pooled by unit.
- As a Kurir, I want to initiate a vendor exchange (take empties to vendor, receive filled stock back) from the stock page.
- As a Kurir, I want to view stock movement history so I can verify my own transfers.
- As a Kasir, I want to view current warehouse stock levels (read-only) to answer customer inquiries.
- As an Owner, I want to view the full stock movement history to audit changes.
- As an Owner/Kurir, I want to record a vendor exchange (take empties to vendor, receive filled stock back) and record the purchase cost paid.
- As an Owner, I want to record an in-house production refill: empty containers are filled, atomically decrementing empty and incrementing filled count.

### 9.2 Functional Requirements

**FR-STK-001 — Computed stock per location**
Stock is computed per product per location:
- For `simple` products: `SUM(quantity IN to location) - SUM(quantity OUT of location)`
- For `refillable` products: computed separately for `container_status = 'filled'` and `container_status = 'empty'`

There is no stored stock column — this avoids sync issues.

**FR-STK-002 — Stock level polling**
The stock levels page polls `GET /api/stock/levels` every **5 seconds** when active. Polling pauses when the browser tab is hidden.

**FR-STK-003 — Stock level display**
Shows one row per product per location: name, unit, filled count (refillable), empty count (refillable), total (simple). Products at zero or negative are highlighted with a warning badge.

Additionally, for each location, a dashed summary row is displayed for each unit that has empty refillable containers:
> **Pool Kosong — {unit}: {total}** (aggregates empty counts across all products sharing the same unit, e.g. Galon Aqua + Galon Vit + Galon Isi Ulang all count toward "Pool Kosong — galon")

This reflects that empty containers of the same unit type are physically interchangeable (cross-brand exchange).

**FR-STK-004 — Receive stock**
Owner records stock received into any active location (warehouse or vehicle):
- `movement_type = 'receive'`, `to_location = any active location`, `from_location = null`
- For `refillable` products: specify `container_status` (`filled` or `empty`) and quantity
- For `simple` products: specify quantity only (`container_status = 'na'`)
- **Does NOT deduct empty containers.** For in-house refill of `selfproduced` products, use FR-STK-011 (production).
- **Multi-product batch:** The system shall allow recording multiple products in a single receive operation. Destination location and optional batch note are shared; each item specifies its own product, container status, quantity, and optional purchase cost. The frontend submits all items via `POST /api/stock/movements/bulk`.

**FR-STK-005 — Truck loading (warehouse → vehicle)**
Before a kurir departs:
- `movement_type = 'transfer'`, `from_location = warehouse`, `to_location = kurir vehicle`
- For `refillable`: specify container status (`filled` or `empty`) — empty containers may be loaded for a vendor exchange run
- This deducts stock from warehouse and adds it to the vehicle's stock
- **Multi-product batch:** The system shall allow selecting multiple products in a single truck loading submission. The from/to location pair and optional note are shared across all items; each item specifies its own product, container status, and quantity. The frontend submits via `POST /api/stock/transfer/bulk`.

**FR-STK-006 — Truck return (vehicle → warehouse)**
When a kurir returns:
- `movement_type = 'transfer'`, `from_location = vehicle`, `to_location = warehouse`
- For `refillable`: specify separate quantities for `filled` (unsold items returned) and `empty` (containers collected from customers) — add separate item rows per container status
- **Multi-product batch:** Same bulk submission as FR-STK-005 — multiple product rows with the same shared from/to location. The frontend submits via `POST /api/stock/transfer/bulk`.

**FR-STK-007 — Defect write-off**
Owner records a defective item. `note` is mandatory — must describe the defect reason.
- **Refillable products:** only `container_status = 'filled'` is accepted. A defective filled container is converted to empty — it is **not** removed from the system. The server atomically creates two `StockMovement` records with a shared `batch_id`:
  1. `from_location = location`, `container_status = 'filled'`, qty N (filled container leaves stock)
  2. `to_location = location`, `container_status = 'empty'`, qty N (converted to empty stock arrives)
  Net effect: `quantity_filled -= N`, `quantity_empty += N` at the same location. Defects on **empty** containers of refillable products are not recorded here — empty container loss is handled through the Vendor Exchange flow.
- **Simple products:** `movement_type = 'defect'`, `from_location = warehouse (or vehicle)`, `to_location = null`. Stock is reduced directly (`quantity_total -= N`).

Frontend: the Status Kontainer dropdown in the Defek tab shows only "Terisi" when a refillable product is selected; the field is hidden entirely for simple products. Selecting a new product resets the container status. A negative-stock hard block applies (see FR-STK-009): if `quantity_filled` (refillable) or `quantity_total` (simple) at the selected location would go below zero, the defect is blocked with a dismiss-only dialog.

**FR-STK-008 — Stock movement history**
Paginated list showing: date/time, product, movement type, container status, quantity, from/to location, note, recorded by. When a movement is linked to a customer's transaction or to a container loan, the customer's name replaces the empty side of the route — e.g. `"Truk Andi → Toko Bu Ani"` for a sale and `"Toko Bu Ani → Truk Andi"` for empty containers received (FR-CON-011).

**FR-STK-009 — Negative stock hard block**
On stock-out operations (dispatch, transfer-out, defect): if the requested quantity would result in stock going below zero, the operation is **blocked**. A dialog is shown listing the affected products with their available and requested quantities. The dialog provides only a dismiss button — the user must revise the quantities before the operation can proceed. Negative stock is not permitted under any circumstance. Operations covered: Transfer tab (FR-STK-015), vendor exchange empty-out, production empty-out, defect/FR-STK-007 (checks `quantity_filled` for refillable, `quantity_total` for simple), transaction stock deduction (FR-TXN-021), container loans outbound (FR-CON-006).

**FR-STK-010 — Vendor exchange**
Owner **or Kurir** records a vendor exchange (taking empties to vendor, receiving filled stock):
- The API endpoint `POST /api/stock/vendor-exchange` accepts: `location_id` (source location), `product_id`, `qty_empty_out` (empties handed to vendor), `qty_filled_in` (filled received back), `purchase_cost` (amount paid to vendor, required)
- The server atomically creates two `StockMovements` records:
  1. `movement_type = 'transfer'`, `from_location = location_id`, `to_location = null`, `container_status = 'empty'`, `quantity = qty_empty_out` (empties sent to vendor)
  2. `movement_type = 'receive'`, `from_location = null`, `to_location = location_id`, `container_status = 'filled'`, `quantity = qty_filled_in`, `purchase_cost = purchase_cost`
- No new DB enum value — vendor exchange is purely a UI/API concept

**FR-STK-011 — In-house production refill**
Owner records an in-house refill for `selfproduced` refillable products (e.g. filling Galon Isi Ulang from the store's own water source):
- Endpoint: `POST /api/stock/production`
- Accepts: `product_id` (must be `refillable` + `selfproduced`), `location_id`, `quantity`, optional `production_cost`, optional `notes`
- Atomically: decrements `quantity_empty` by `quantity`; increments `quantity_filled` by `quantity`
- Creates a `StockMovement` record with `movement_type = 'production'`, `from_location = location_id`, `to_location = location_id`
- Available to Owner and Kasir

**FR-STK-012 — Date filter for stock movement history**
The movement history shall be filtered by date. `GET /api/stock/movements` accepts an optional `date` query param (YYYY-MM-DD, interpreted in WIB timezone). When provided, only movements whose `created_at` falls on that date in WIB are returned. When omitted, the API defaults to today WIB. The frontend filter defaults to today WIB and is lazy-loaded the first time the Riwayat tab is opened.

**FR-STK-013 — Bulk vendor exchange (multi-product)**
The Vendor Exchange tab shall support submitting multiple products in a single operation, mirroring the bulk pattern of FR-STK-004 (Receive) and FR-STK-005/006 (Transfer). The form layout is:
1. **Shared location** — a single location picker (truk / gudang) at the top of the form, applying to all items
2. **Per-item product rows** — each row contains: Product selector, Jumlah Kosong Diserahkan, Jumlah Terisi Diterima, **Harga Beli Satuan (Rp)**, Biaya Pembelian (Rp). Rows can be added with "+ Tambah Produk" and removed (remove button is disabled when only one row remains).
3. **Auto-computed item purchase cost** — the per-item **Biaya Pembelian (Rp)** field is filled automatically as `harga beli satuan × Jumlah Terisi Diterima`. It is recalculated whenever Harga Beli Satuan or Jumlah Terisi Diterima changes. The field keeps its manual-override affordance: once the user types a value into it, auto-calculation pauses for that row; clearing the field re-enables auto-calculation (and immediately re-derives the value from the current harga satuan × jumlah terisi). Harga Beli Satuan itself is optional and UI-only — it is **not** sent to the API.
4. **Shared catatan** (optional) at the bottom, applying to all items
5. **Total Biaya Pembelian** — a read-only computed sum row showing the aggregate purchase cost across all items (`Σ` Biaya Pembelian per item). Because each item total is auto-filled, this row populates automatically as quantities and unit prices are entered.
6. A single **"Simpan Pertukaran"** button that submits all items at once via `POST /api/stock/vendor-exchange/bulk`

The server creates two `StockMovements` records per item atomically (same as single-product `POST /api/stock/vendor-exchange`). The request payload is unchanged: each item still sends `purchase_cost` as its per-item total (whether auto-computed or manually overridden).

**FR-STK-015 — Negative stock hard block for Transfer tab**
Before submitting a transfer, the frontend checks each item's requested quantity against the current stock level at the source location (`from_location_id`). For simple products, `quantity_total` is used; for refillable products, `quantity_filled` (if `container_status = filled`) or `quantity_empty` (if `container_status = empty`) is used. If any item would result in negative stock (available − requested < 0), the transfer is **blocked**: a dialog is displayed listing the affected products with their available and requested quantities, providing only a dismiss button. The user must revise the quantities before the transfer can be submitted. The check runs on every submit attempt and uses the `levels` data already loaded on the Stock page.

**FR-STK-016 — Auto-populate Transfer tab from vehicle stock**
When the user selects a vehicle location as the "Dari Lokasi" in the Transfer tab, the item list is automatically pre-filled with all products currently stocked on that vehicle, using the `levels` data already loaded on page mount. Population rules:
- `simple` product with `quantity_total > 0` → one row with `container_status = na` and `quantity = quantity_total`
- `refillable` product with `quantity_filled > 0` → one row with `container_status = filled` and `quantity = quantity_filled`
- `refillable` product with `quantity_empty > 0` → one row with `container_status = empty` and `quantity = quantity_empty`

If the vehicle has no stock, the list resets to a single blank row (no banner). When the user switches the source location to a warehouse or clears it, the list also resets to a single blank row. When switching between two vehicle locations, the list re-populates with the newly selected vehicle’s stock. The user can still edit quantities, remove rows, or add rows after auto-population. The negative-stock hard block (FR-STK-015) continues to apply normally after auto-population. No new API endpoints are required — the feature reads from `levels` state already maintained by the Stock page.

---

**FR-STK-017 — Stock Movement Reversal**

Owner can cancel any stock movement (except `dispatch`) from the **Riwayat** tab to correct accidental input errors.

**Trigger:** "Batalkan" button visible on each movement row in the Riwayat tab. Visible to owner only. Hidden when:
- `movement_type = 'dispatch'` (sale movements cannot be reversed here; use transaction cancellation)
- `transaction_id` is set (any movement written by a transaction, including empty containers received during a sale; use transaction cancellation). The API rejects these with `"Pergerakan ini bagian dari transaksi. Batalkan transaksinya."`
- `is_reversed = true` (already cancelled)
- `is_reversal = true` (is itself a correction movement)

**Confirmation:** A `ConfirmDialog` is shown before reversal. Text: *"Batalkan '[Tipe]' untuk [Produk] (qty: [N])? Semua pergerakan dalam batch yang sama juga akan dibatalkan."*

**Reversal logic (server-side, atomic):**
1. Load all `StockMovement` records sharing the same `batch_id` as the target movement.
2. For each original: create compensating movement with `from_location_id` <-> `to_location_id` swapped; set `is_reversal = true` on new; set `is_reversed = true` on original.
3. All changes committed in a single transaction.
4. If any movements in the batch have a `container_loan_id`, the linked `ContainerLoan` records are marked `is_reversed = true` — inside the same DB transaction as steps 2–3 — and are excluded from future container loan queries (same pattern as stock movement reversal). This is how an Owner cancels a return without a sale (FR-CON-008).

**UI feedback:**
- Reversed rows: strikethrough product name, reduced opacity, orange **"Dibatalkan"** badge.
- Compensating rows: blue **"Koreksi"** badge.
- `purchase_cost` excluded from cash flow / dashboard when `is_reversed = true`.

**Endpoint:** `POST /api/stock/movements/{id}/reverse` — owner only.

---

**FR-STK-018 — Stock Adjustment**

Owner can create manual stock adjustments (one or more products in a single operation) to reconcile physical stock with the system stock count.

**Tab:** **"Penyesuaian"** tab (owner only) on the Stock page, after the "Defek/Rusak" tab.

**Form layout (bulk cart pattern — mirrors Receive/Transfer tabs):**
- **Lokasi** (required, shared across all items)
- **Item rows** (one or more; minimum 1 — remove button disabled on the last row):
  - **Produk** (required)
  - **Status Kontainer** (required for refillable products only) — `filled` / `empty`
  - **Jumlah** (required) — positive integer ≥ 1; minimum 1; quantity is always positive — direction is set by the toggle
  - **Tipe Penyesuaian toggle** (per item) — green **"+ Tambah"** (add stock) / red **"− Kurangi"** (remove stock); defaults to Tambah
- **"+ Tambah Produk"** button to add a new item row
- **Alasan / Catatan** (required, shared across all items)

**Movement type:** `adjustment` (stored as string `"Adjustment"` in DB — no schema migration needed).

**Endpoints:**
- `POST /api/stock/adjustment` — original single-item endpoint; **kept unchanged** for backward compatibility.
- `POST /api/stock/adjustment/bulk` — new bulk endpoint (owner only); body: `{ location_id, note, items: [{ product_id, adjustment_quantity, container_status? }] }`. The server creates one `StockMovement` per item, all sharing a single `batch_id` for atomic reversal.


### 9.3 Validation Rules

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-STK-001 | `product_id` | Required, active product | `"Produk wajib dipilih."` |
| VAL-STK-002 | `movement_type` | Required, valid enum | `"Tipe pergerakan wajib dipilih."` |
| VAL-STK-003 | `container_status` | Required `filled`/`empty` for refillable; must be `na` for simple | `"Status kontainer wajib dipilih untuk produk refillable."` |
| VAL-STK-004 | `quantity` | Required, positive integer, min 1 | `"Jumlah wajib diisi."` / `"Jumlah minimal 1."` |
| VAL-STK-005 | `to_location_id` | Required for `receive`; for `transfer`: required unless it is a vendor handover (`to_location` may be null when sending empties to external vendor) | `"Lokasi tujuan wajib dipilih."` |
| VAL-STK-006 | `from_location_id` | Required for `transfer`, `dispatch`, `defect` | `"Lokasi asal wajib dipilih."` |
| VAL-STK-007 | `note` | Required for `defect`; optional otherwise, max 255 chars | `"Catatan wajib diisi untuk barang cacat."` / `"Catatan tidak boleh lebih dari 255 karakter."` |
| VAL-STK-008 | `purchase_cost` | Required for vendor exchange (`POST /api/stock/vendor-exchange` and `/bulk`); must be a positive decimal. On the Tukar Agent form this is the per-item total, auto-derived as `harga beli satuan × Jumlah Terisi Diterima` (manual override allowed) | `"Biaya pembelian wajib diisi untuk pertukaran vendor."` / `"Biaya pembelian harus berupa angka positif."` |
| VAL-STK-009 | `product_id` (production) | Must be a `refillable` product with `production_type = 'selfproduced'` | `"Produksi hanya berlaku untuk produk isi ulang produksi sendiri."` |
| VAL-STK-010 | `quantity` (production) | Required, positive integer, min 1 | `"Jumlah produksi wajib diisi dan minimal 1."` |
| VAL-STK-011 | `unit_purchase_cost` (vendor exchange, UI only) | Optional, integer ≥ 0; captured on the Tukar Agent form to derive the per-item `purchase_cost` (`harga beli satuan × Jumlah Terisi Diterima`). Not sent to the API and not persisted | `"Harga beli satuan harus berupa angka positif."` |

### 9.4 UI Behavior

- **Stock levels page:** Cards per location (Gudang + each truck) — one card per product showing: filled count + empty count (refillable) or total (simple); dashed Pool Kosong summary row per unit with empty aggregation; polling every 5s; `"Terakhir diperbarui: X detik yang lalu"`
- **Tab visibility by role:** Owner sees all tabs (Level Stok, Riwayat, Terima Stok, Tukar Agent, Produksi, Transfer, Defek/Rusak, **Kontainer**). Kurir sees: Level Stok, Riwayat, Transfer, Tukar Agent. Kasir sees: Level Stok only (read-only).
- **Receive form:** Shared location picker at top → one or more item rows (each: product, container status, quantity, optional purchase cost) → "+ Tambah Produk" button to add rows → shared note → "Terima Semua Stok" button. Minimum 1 row; remove button disabled on the last row. Calls `POST /api/stock/movements/bulk`.
- **Transfer form (loading / return):** Shared from/to location pickers at top → one or more item rows (each: product, container status, quantity) → "+ Tambah Produk" button → shared note → "Transfer Stok" button. Tab subtitle reads: *"Pindahkan stok antar lokasi. Gunakan untuk muat truk (gudang → kendaraan) atau barang kembali (kendaraan → gudang)."* Calls `POST /api/stock/transfer/bulk`.
- **Defect form:** Product picker → location picker → container status → quantity → mandatory note
- **Vendor exchange form (FR-STK-013):** Shared location picker at top → one or more item rows (each: product, Jumlah Kosong Diserahkan, Jumlah Terisi Diterima, **Harga Beli Satuan (Rp)**, Biaya Pembelian (Rp)) → "+ Tambah Produk" button → shared note → Total Biaya Pembelian computed row → "Simpan Pertukaran" button. Entering **Harga Beli Satuan** and/or **Jumlah Terisi Diterima** auto-fills that row's **Biaya Pembelian** (`harga beli satuan × jumlah terisi`), which stays editable as a manual override — typing a value pauses the auto-calc for that row, clearing the field resumes it. The **Total Biaya Pembelian** row keeps its `Σ` formula over the item totals, so it populates automatically. Calls `POST /api/stock/vendor-exchange/bulk`; the payload still sends `purchase_cost` per item (no API change).
- **Movement history:** Date filter at top of Riwayat tab (same pattern as FR-DSH-006): `<input type="date">` + conditional "Hari Ini" button; defaults to today WIB; calling `GET /api/stock/movements?date=YYYY-MM-DD`. Movements are lazy-loaded when the tab is first opened (and reloaded when date changes). Newest first; movement type badge (Terima/Transfer/Cacat); container status badge (Isi/Kosong/N/A). Purchase cost is hidden for `vendor_exchange` movements when the role is Kurir or Kasir (purchase cost is owner-only business information; cost from `dispatch` movements — i.e. selling transactions — remains visible to all roles).
- **Empty state (levels):** `"Tidak ada produk. Tambahkan produk untuk melacak stok."`
- **Empty state (history):** `"Belum ada pergerakan stok tercatat."`
- **Notifikasi Toast:** Terima stok → `"Stok berhasil diterima."` · Transfer → `"Transfer stok berhasil."` · Defek → `"Defek berhasil dicatat."` · Tukar agent → `"Tukar agent berhasil dicatat."` · Produksi → `"Produksi berhasil dicatat."` · Kembalian kontainer → `"Pengembalian berhasil dicatat."` · Gagal → `"Gagal menyimpan. Periksa kembali data."`

---

## 10. Module: Transactions (FR-TXN)

**Accessible by:** Kurir (delivery transactions, view own); Kasir (counter, view own); Owner (view all, cancel, create any type)

### 10.1 User Stories

- As a Kurir, I want to create a delivery transaction from my truck stock, recording which customer and what was delivered.
- As a Kasir, I want to create a counter sale from warehouse stock when a customer walks in.
- As a Kasir/Owner, I want to create a sale without selecting a customer for anonymous walk-in purchases.
- As any staff, I want to record partial payment and leave the remainder as customer debt.
- As any staff, I want to optionally collect an old customer debt payment at the same time as a new transaction.
- As any staff, I want to record empty containers returned by the customer at the time of delivery, for any refillable product — not only the products in this sale.
- As a Kurir/Kasir, I want to record empty containers a customer hands back without buying anything, from the same transaction overlay (FR-CON-008).
- As a Kasir/Owner, I want the empty container a walk-in hands over in an anonymous exchange to be added to empty stock.
- As an Owner, I want to see all transactions from all staff.
- As an Owner, I want to cancel any transaction, knowing stock will be automatically reversed.

### 10.2 Functional Requirements

**FR-TXN-001 — Create transaction (3-step flow)**
All transaction types use the same 3-step flow:

1. **Langkah 1 — Pilih Pelanggan:**
   - Kurir: customer selection is **required** (delivery always has an identifiable customer)
   - Kasir / Owner: customer selection is **optional** — a "Lewati (Tanpa Pelanggan)" button allows skipping for anonymous walk-in sales
   - Searchable list by name and phone number; outstanding debt shown on each customer row

2. **Langkah 2 — Pilih Produk & Kontainer Kosong:**
   - Tipe Transaksi and Lokasi Stok are **locked and auto-filled** based on the user's role:
     - Kasir: `type = counter`, `location = warehouse` (read-only, cannot be changed)
     - Kurir: `type = delivery`, `location = their assigned vehicle` (read-only, cannot be changed)
     - Owner: can select `counter` or `delivery`; location selected via dropdown
   - A toggle at the top switches between **Produk** and **Kontainer Kosong (n)**, where `n` is the total number of empty containers entered. It is shown whenever a customer is selected or the sale is anonymous ("Lewati").
   - **Produk:** products listed with inline quantity control: − button, direct keyboard-editable number input, + button. Running total shown at bottom.
   - **Kontainer Kosong:** every active refillable product with the same −/input/+ control, independent of the cart (FR-CON-002). With a customer, each row shows the customer's current container balance and a soft over-return warning (FR-CON-009).
   - Warning banner if refillable products are added without a customer: `"Tanpa pelanggan — pinjaman kontainer tidak dicatat; kontainer kosong yang diterima tetap masuk stok kosong."`
   - Footer button: cart has items → `"Lanjut ke Konfirmasi"`; cart empty, a customer selected, empty containers entered, and not fulfilling an assignment → `"Lanjut: Pengembalian Kontainer"`, which continues to the return-only confirmation of FR-CON-008 (no transaction is created); otherwise disabled.

3. **Langkah 3 — Tinjau & Kirim:**
   - Order summary card; shows "Tanpa Pelanggan" if no customer selected
   - If customer has outstanding debt: **red highlighted block** showing "Total Hutang Pelanggan: Rp X" above the payment field
   - Payment method selector (default: Tunai)
   - Jumlah Dibayar input (default: transaction total, editable downward to 0)
   - If customer has outstanding debt: optional **"Bayar Hutang Lama (Rp)"** field — when filled, creates a separate `DebtPayments` record on submit alongside the transaction
   - If empty containers were entered in Langkah 2: a read-only **"Kontainer Kosong Diterima"** block lists them per product (changed by going back to Langkah 2), followed by the soft over-return warning of FR-CON-009 when it applies
   - Sisa utang shown automatically below Jumlah Dibayar
   - Notes textarea (optional)
   - "Kirim Transaksi" bottom-anchored

On submit, the system shall:
- Create a `Transactions` record with `status = 'completed'`, `staff_id = current user`, `transaction_type` based on context
- Create `TransactionItems` records with `unit_price` snapshotted at creation time
- Create `StockMovements` records with `movement_type = 'dispatch'` for each item (deducts `quantity_filled` from source location for refillable; deducts `quantity_total` for simple)
- Create a `Payments` record with `paid_amount` (if > 0)
- For `refillable` products, if customer selected: create `ContainerLoans` records (positive quantity = containers lent to customer)
- For empty containers entered in Langkah 2 (`container_returns`, any active refillable product): create `StockMovements` records (`movement_type = 'receive'`, `container_status = 'empty'`, at source location) and, if a customer is selected, `ContainerLoans` records (negative quantity). Without a customer only the stock movement is created (FR-TXN-012).
- If `debt_payment_amount > 0`: create a `DebtPayments` record for the customer

**FR-TXN-002 — Transaction types and stock source**

| Type | Created by | Stock source | Stock deducted? |
|---|---|---|---|
| `delivery` | Owner / Kurir | Vehicle (kurir: assigned vehicle; owner: any active vehicle) | Yes — `dispatch` from vehicle |
| `counter` | Owner / Kasir | Warehouse | Yes — `dispatch` from warehouse |

**FR-TXN-003 — Price snapshot**
`TransactionItems.unit_price` is immutable after creation. Effective unit price = custom price for the customer (if any) or product base price.

**FR-TXN-004 — Total and debt amount**
- `total_amount = SUM(quantity × unit_price)`
- `debt_amount = total_amount - paid_amount` (computed, stored for query performance)
- `paid_amount` may be 0 (full debt), partial, or equal to `total_amount` (fully paid)

**FR-TXN-005 — Payment method**
Staff selects payment method: `cash`, `transfer`, or `qris`. In Phase 1, `qris` is recorded manually.

**FR-TXN-006 — Transaction list — Kurir/Kasir**
Staff sees only their own transactions, filtered by the selected date (see FR-TXN-015). List shows: tanggal, pelanggan (or "Tanpa Pelanggan"), total, lunas, sisa utang, status badge, metode bayar.

**FR-TXN-007 — Transaction list — Owner**
Owner sees all transactions, filtered by the selected date (see FR-TXN-015). List shows: tanggal, pelanggan, staff, tipe transaksi, total, lunas, sisa utang, status badge.

**FR-TXN-008 — Transaction detail**
Shows: customer info (or "Tanpa Pelanggan"), staff name, transaction type, all items (product, qty, unit price, subtotal), total, paid amount, debt amount, payment method, status, notes, container returns recorded.

Container returns are derived from the transaction's original `receive`/`empty` stock movements (correction rows with `is_reversal = true` excluded), so anonymous returns are included and a cancelled transaction never shows its compensating loan rows as returns. Both the Transactions page and the Dashboard load the detail through `GET /api/transactions/{id}` and render a **"Kontainer Kosong Diterima"** section (product × quantity) when the list is not empty.

**FR-TXN-009 — Cancel transaction**
Only Owner can cancel a transaction. On cancellation:
- System creates compensating `StockMovements` records (`movement_type = 'receive'`, back to the original source location) for each item — restoring stock to source location
- System creates compensating `ContainerLoans` records (negative quantity) to reverse any loans recorded at creation
- Container returns recorded at creation are also reversed: a compensating positive `ContainerLoans` record per return loan, and a compensating `dispatch`/`empty` StockMovement (`is_reversal = true`) for each original return **movement** — so anonymous returns, which have no loan, are reversed too. A return movement that was already reversed is skipped.
- `status` is set to `'cancelled'`

**FR-TXN-010 — No edit transaction**
Transactions cannot be edited after creation. To correct a mistake, cancel the transaction and create a new one.

**FR-TXN-011 — Refillable product stock handling**
Selling a refillable product creates a `dispatch` StockMovement (`quantity_filled -= qty` at source location) and, if a customer is selected, a `ContainerLoans` record (positive qty = containers lent).

Container return recorded in Langkah 2 (any active refillable product, independent of the cart):
- Creates a `receive` StockMovement: `container_status = 'empty'`, `quantity_empty += returned_qty` at source location
- Creates a `ContainerLoans` record (negative qty) if customer is selected

**FR-TXN-012 — Anonymous sale (no customer)**
Kasir and Owner may create a transaction without selecting a customer (`customer_id = null`). In this case:
- No `ContainerLoans` records are created (no customer to track against)
- Empty containers the walk-in hands over are still recorded: the **Kontainer Kosong** toggle defaults to the refillable quantity sold (an exchange) and each entry creates a `receive`/`empty` StockMovement at the location, so empty stock stays correct. Returning empties **without** a sale always requires a customer (FR-CON-008).
- A warning banner is shown in Step 2 if refillable products are in the cart

**FR-TXN-013 — Status model**
All transactions are created with `status = 'completed'`. There is no `pending` state. A transaction's status can only change to `'cancelled'` via the cancel action (FR-TXN-009).

**FR-TXN-014 — Minimum items**
A transaction must have at least one item. When the cart is empty but empty containers are entered for a selected customer, Langkah 2 continues to the return-only flow of FR-CON-008, which creates no transaction. Otherwise the button stays disabled until one product is added.

**FR-TXN-015 — Date filter for transaction list and assignment list**
The transaction list and assignment list share a single date filter. `GET /api/transactions` accepts an optional `date` query param (YYYY-MM-DD, interpreted in WIB timezone). When provided, only transactions whose `created_at` falls on that date in WIB are returned. When omitted, the API defaults to today WIB. `GET /api/assignments` accepts the same optional `date` query param; when provided, only assignments whose `created_at` falls on that date in WIB are returned. The frontend uses a single `selectedDate` state defaulting to today WIB; the date filter row is always visible above the status tabs regardless of the active tab.

**FR-TXN-016 — Delivery Assignment creation (Owner/Kasir)**
Owner and Kasir can create a delivery assignment for a Kurir. An assignment is a pure task record — it has zero stock side effects. No stock is reserved or deducted at creation time.
- Endpoint: `POST /api/assignments`
- Body: `{ kurir_id, customer_id, location_id, items: [{ product_id, quantity, unit_price }], notes? }`
- `location_id` is required and must be an active location (warehouse or vehicle). It represents the stock source from which the Kurir will dispatch goods when fulfilling the assignment.
- Server creates a `DeliveryAssignment` record with `status = 'pending'` and stores the chosen `location_id`.
- The UI uses a 2-step overlay: **Step 1** = select Kurir + Customer + Location (any active warehouse or vehicle, shown as a button list); **Step 2** = select products + notes. The "Lanjut" button is disabled until all three are selected.

**FR-TXN-017 — Assignment list**
All roles can view the Penugasan tab on the Transactions page.
- Endpoint: `GET /api/assignments?date=YYYY-MM-DD` (date param shared with transaction date filter; see FR-TXN-015)
- Owner/Kasir: all assignments. Kurir: only assignments where `kurir_id = currentUser.id`
- List shows: status badge, date, customer name, kurir name, items summary, notes
- Kurir's default tab on the Transactions page is Penugasan

**FR-TXN-018 — Assignment fulfillment (Kurir)**
Kurir can process a pending assignment by pressing "Proses". This opens the standard transaction overlay pre-populated with the assignment's customer, items, and stock location. The **Lokasi Stok** field is pre-filled from `assignment.location_id` and locked (read-only). On confirm, the system calls `POST /api/assignments/{id}/fulfill` which:
1. Uses the stored `location_id` on the assignment as the stock source (falls back to the kurir's assigned vehicle for legacy assignments that predate this field)
2. Creates a `delivery` transaction dispatching stock based on the actual delivered items (falls back to the assignment's original items if none supplied)
3. Marks the assignment `status = 'fulfilled'` and stores `transaction_id`

The kurir may adjust item quantities in Step 2 before confirming (e.g., partial delivery). If the delivered items differ from the assignment (quantity changed, product added or removed), the **Notes field becomes mandatory** and the submit is blocked with a toast until notes are filled in. Stock is deducted and the transaction total is calculated from the actual delivered quantities, not the assignment's planned quantities.

**FR-TXN-019 — Assignment cancellation (Owner/Kasir)**
Owner and Kasir can cancel a pending assignment via a confirm dialog. No stock effects.
- Endpoint: `PUT /api/assignments/{id}/cancel`
- Sets `status = 'cancelled'`

**FR-TXN-020 — Assignment status model**
`DeliveryAssignmentStatus` has three values: `pending`, `fulfilled`, `cancelled`. Only `pending` assignments can be processed or cancelled.

**FR-TXN-021 — Negative stock hard block on transaction creation**
Before submitting in Langkah 3, the frontend checks each cart item's quantity against the current stock level at the selected `location_id`. For refillable products, `quantity_filled` is used (transactions always dispatch filled stock); for simple products, `quantity_total` is used. If any item would result in negative stock (available − quantity < 0), the transaction is **blocked**: a dialog is shown listing the affected products with their available and requested quantities, providing only a dismiss button. The user must reduce the quantities before the transaction can be submitted. This applies to both regular transaction creation and Kurir fulfillment of a delivery assignment. Stock levels are loaded in the page's `load()` function alongside other data.

### 10.3 Validation Rules

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-TXN-001 | `customer_id` | Required for Kurir; optional for Kasir/Owner | `"Pelanggan wajib dipilih."` (kurir only) |
| VAL-TXN-002 | `items` | At least one item | `"Tambahkan minimal satu produk."` |
| VAL-TXN-003 | `items[].product_id` | Active product | `"Produk yang dipilih tidak valid."` |
| VAL-TXN-004 | `items[].quantity` | Required, positive integer, min 1 | `"Jumlah minimal 1."` |
| VAL-TXN-005 | `payment_method` | Required, `cash`/`transfer`/`qris` | `"Metode pembayaran wajib dipilih."` |
| VAL-TXN-006 | `paid_amount` | Required, 0 ≤ paid_amount ≤ total_amount | `"Jumlah bayar tidak boleh melebihi total transaksi."` |
| VAL-TXN-007 | `notes` | Optional, max 500 chars | `"Catatan tidak boleh lebih dari 500 karakter."` |
| VAL-TXN-008 | `transaction_type` | Must be valid per role: kurir → `delivery` only; kasir → `counter` only | `"Tipe transaksi tidak valid untuk peran Anda."` |
| VAL-TXN-009 | `container_returns[].quantity` | Non-negative integer; entries of 0 are ignored | `"Jumlah kembalian kontainer tidak boleh negatif."` |
| VAL-TXN-010 | `debt_payment_amount` | Optional, non-negative; only applicable if customer has outstanding debt | `"Jumlah pembayaran hutang tidak valid."` |
| VAL-TXN-011 | `container_returns[].product_id` | Active `refillable` product (need not be in `items`) | `"Kontainer kosong hanya berlaku untuk produk refillable yang aktif."` |

### 10.4 UI Behavior

- **Transaction form (all roles — mobile-first):**
  - Step indicators at top (1 → 2 → 3)
  - Langkah 1: Full-screen searchable customer list (min 44px row height); debt indicator on each customer row; "Lewati (Tanpa Pelanggan)" button at footer for Kasir/Owner only
  - Langkah 2: Tipe Transaksi and Lokasi Stok shown as read-only labels for Kasir/Kurir; Owner sees dropdowns (counter/delivery only); toggle **Produk / Kontainer Kosong (n)**; active product list with −/input/+ quantity control (input is directly editable via keyboard for large quantities); Kontainer Kosong panel per FR-CON-002/009; running total at bottom (replaced by `"Kontainer Kosong: N unit"` when only containers are entered); yellow refillable warning banner shown if no customer; tombol "Lanjut" bottom-anchored with the labels of FR-TXN-001
  - Langkah 3 (with a sale): Summary card (shows "Tanpa Pelanggan" if no customer), read-only "Kontainer Kosong Diterima" block when containers were entered, payment method selector (3 large buttons, default = **Tunai/Cash**), red debt box if customer has outstanding debt, Jumlah Dibayar input (default = total, editable), optional "Bayar Hutang Lama" input (visible only if customer has debt), sisa utang shown automatically, notes textarea, "Kirim Transaksi" button bottom-anchored
  - Langkah 3 (containers only, FR-CON-008): title `"Pengembalian — {pelanggan}"`; summary card (Pelanggan, Lokasi, product × quantity with the balance after the return), soft over-return warning, notes textarea, "Simpan Pengembalian" button bottom-anchored; no payment section

- **Transaction list:**
  - Date filter above status tabs: `<input type="date">` defaulting to today WIB + conditional "Hari Ini" shortcut button (hidden when already on today); always visible for all tabs. On transaction tabs calls `GET /api/transactions?date=YYYY-MM-DD`; on Penugasan tab calls `GET /api/assignments?date=YYYY-MM-DD` (see FR-TXN-015).
  - Filter: Semua / Selesai / Dibatalkan / **Penugasan** — Penugasan tab shows assignment cards (see FR-TXN-016–FR-TXN-020); default tab for Kurir is Penugasan
  - Owner: additional filter by transaction type (hidden on Penugasan tab)
  - Status badges: Selesai (hijau), Dibatalkan (abu-abu), Menunggu (kuning for assignments)
  - Debt indicator: show "Ada utang: Rp X" in red on rows with outstanding debt
  - **Pengembalian Kontainer cards (FR-CON-008):** returns without a sale on the selected date (`GET /api/container-returns?date=`) are merged into the list, newest first, as cards with a **"Kontainer Kosong"** badge, a status badge (Selesai, or Dibatalkan once reversed), customer, location, items (`2× Gas LPG 3 kg`), note, and — for the Owner — the staff name. They appear under Semua / Selesai / Dibatalkan by status and are hidden while the Owner's type filter is not "Semua Tipe". The **"Batalkan"** action on these cards is Owner-only.
  - "Batalkan" button visible for any non-cancelled transaction (own for kurir/kasir; any for owner)
  - "Buat Penugasan" button in header (Owner/Kasir only)
  - "Ubah" button on any non-cancelled transaction created by the signed-in user, or on any transaction for the Owner; opens the edit form with a mandatory reason (FR-STL-008). Setelah tanggalnya disetujui, tombolnya tetap tampil tetapi API menolaknya (Gerbang B, FR-STL-002).
  - **"Tutup Kas" button in header — Kurir and Kasir only** (FR-STL-012); opens `/settlement`. Not rendered for the Owner, who reaches the same page from the Lainnya hub (`/lainnya`).
  - When the signed-in user has an unsettled earlier business day: a red banner appears above the date filter with a "Buka Tutup Kas" button and **"+ Transaksi Baru" is disabled** (FR-STL-002). The Owner is never blocked, so neither appears for them.

- **Cancel confirmation dialog:**
  - For all cancels: `"Batalkan transaksi ini? Stok akan dikembalikan secara otomatis."`

- **QRIS note:** Inline info banner when `method = 'qris'` — `"Integrasi QRIS otomatis hadir di Fase 2. Konfirmasi pembayaran secara manual."`

- **Empty state:** `"Belum ada transaksi."` (kurir/kasir) / `"Belum ada transaksi tercatat."` (owner)
- **Notifikasi Toast:** Buat transaksi → `"Transaksi berhasil dibuat."` · Batalkan transaksi → `"Transaksi berhasil dibatalkan."` · Tambah pembayaran → `"Pembayaran berhasil dicatat."` · Buat penugasan → `"Penugasan berhasil dibuat."` · Batalkan penugasan → `"Penugasan berhasil dibatalkan."` · Selesaikan penugasan → `"Penugasan berhasil diselesaikan."` · Simpan pengembalian kontainer → `"Pengembalian kontainer berhasil dicatat."` · Batalkan pengembalian kontainer → `"Pengembalian kontainer berhasil dibatalkan."` · Gagal → `"Terjadi kesalahan. Silakan coba lagi."`

---

## 11. Module: Payments & Debt (FR-PAY)

**Accessible by:** Owner (full — record and view all); Kurir/Kasir (view own transactions' payment status)

### 11.1 User Stories

- As an Owner, I want to record additional payment on a partially-paid transaction until it is fully settled.
- As an Owner, I want to record a standalone debt payment from a customer who is settling old debt without a new transaction.
- As an Owner, I want to see the outstanding debt balance per customer.
- As Kurir/Kasir, I want to see the payment status of my own transactions.

### 11.2 Functional Requirements

**FR-PAY-001 — Payment record at transaction creation**
A `Payments` record is created when a transaction is submitted, with `amount = paid_amount`. If `paid_amount = 0`, no Payments record is created.

**FR-PAY-002 — Additional payment on transaction**
Owner can record additional payment(s) on any transaction via `POST /api/transactions/{id}/payments` until `SUM(Payments.amount) = total_amount`.
Sejak FR-STL-007, kurir dan kasir juga dapat mencatat pembayaran pada transaksi yang mereka buat sendiri
(`staff_id` = pengguna yang sedang masuk), sehingga uang yang mereka terima dapat diatribusikan ke settlement
hariannya. Setiap baris `Payments` menyimpan penerima uang pada kolom `created_by` (baris lama tanpa `created_by`
dianggap milik `transactions.staff_id`). Mencatat pembayaran pada hari yang belum disetujui tetap diperbolehkan
walau pengguna terkena Gerbang A, karena menagih hutang lama adalah perbaikan data, bukan pekerjaan baru.

**FR-PAY-003 — Transaction payment status**
Derived:
- `SUM = 0` → **Belum Bayar**
- `0 < SUM < total_amount` → **Bayar Sebagian**
- `SUM = total_amount` → **Lunas**

**FR-PAY-004 — Standalone debt settlement (DebtPayments)**
Owner records a lump-sum payment from a customer settling accumulated debt, not tied to a specific transaction. Via `POST /api/debt-payments`.

**FR-PAY-005 — Customer outstanding debt**
Computed: `SUM(Transactions.debt_amount WHERE customer) - SUM(DebtPayments.amount WHERE customer)`. Visible on customer detail page.

**FR-PAY-006 — QRIS Phase 1 limitation**
`qris` is recorded as method only. Note: `"Integrasi gateway QRIS akan hadir di Fase 2. Tandai pembayaran secara manual untuk saat ini."`

### 11.3 Validation Rules

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-PAY-001 | `amount` (additional) | Required, positive, ≤ remaining unpaid | `"Jumlah bayar melebihi sisa tagihan."` |
| VAL-PAY-002 | `method` | Required, `cash`/`transfer`/`qris` | `"Metode pembayaran wajib dipilih."` |
| VAL-PAY-003 | `reference_no` | Optional, max 100 chars | `"Nomor referensi tidak boleh lebih dari 100 karakter."` |
| VAL-PAY-004 | `amount` (debt payment) | Required, positive | `"Jumlah pembayaran wajib diisi dan harus positif."` |
| VAL-PAY-005 | `customer_id` (debt payment) | Required, active customer | `"Pelanggan wajib dipilih."` |

### 11.4 UI Behavior

- **Transaction detail:** Payment section shows paid so far, remaining debt, each payment event
- **"Tambah Pembayaran" button:** Visible to Owner when `SUM(paid) < total_amount`; opens bottom-sheet: amount input (default = remaining), method selector, optional ref number
- **Payment status badges:** Belum Bayar (merah), Bayar Sebagian (oranye), Lunas (hijau)
- **Customer detail — debt section:** Total outstanding; tombol "Catat Pelunasan Utang"
- **Debt payment form:** Customer name (read-only), amount, method, optional ref number, notes
- **QRIS note:** Inline info banner
- **Notifikasi Toast:** Catat pembayaran hutang → `"Pembayaran berhasil dicatat."` · Gagal → `"Terjadi kesalahan. Silakan coba lagi."`

---

## 12. Module: Container Loans (FR-CON)

**Accessible by:** Owner (full); Kurir/Kasir (record returns during a transaction or without a sale from the transaction overlay, and view a customer's container balance and history — see FR-TXN-001, FR-CON-008–010)

### 12.0 Konsep: Semantik Kuantitas

Setiap baris `ContainerLoans` mencatat **satu peristiwa** pertukaran kontainer antara bisnis dan pelanggan:

| `quantity` | Arti | Contoh |
|---|---|---|
| **+N (positif)** | Kita menyerahkan N kontainer **terisi** kepada pelanggan — pelanggan kini memegang aset kita | Antar 10 galon terisi ke Bu Ani |
| **−N (negatif)** | Pelanggan menyerahkan N kontainer **kosong** kepada kita — kita kini memegang kontainer milik pelanggan | Bu Ani mengembalikan 20 galon kosong |

**Net = SUM(quantity)** per kombinasi pelanggan + produk:

| Net | Makna bisnis |
|---|---|
| **> 0** | Pelanggan masih memegang kontainer milik kita yang belum dikembalikan |
| **= 0** | Seimbang — tidak ada yang berhutang kontainer |
| **< 0** | Kita memegang kontainer kosong milik pelanggan — wajib dikirim kembali sebagai galon terisi pada pengiriman berikutnya |

**Contoh Kasus 1 — Bu Ani (net negatif — kita berutang ke pelanggan)**
Kurir antar 10 galon Aqua terisi, Bu Ani kembalikan 20 galon kosong.
- Loan +10 (10 terisi diantar)
- Return −20 (20 kosong diterima)
- **Net = −10** → Kita memegang 10 kontainer Bu Ani; wajib isi dan antar 10 galon ekstra di kunjungan berikutnya.

**Contoh Kasus 2 — Pak Joko (net positif — pelanggan berutang ke kita)**
Kurir antar 20 galon Aqua terisi, Pak Joko kembalikan 10 galon kosong.
- Loan +20 (20 terisi diantar)
- Return −10 (10 kosong diterima)
- **Net = +10** → Pak Joko masih memegang 10 kontainer milik kita yang belum dikembalikan.

### 12.1 User Stories

- As an Owner, I want to see which customers hold our unreturned containers (net > 0) so I can follow up.
- As an Owner, I want to see which customers have returned more empties than filled deliveries (net < 0) so I know how many filled containers I owe them on the next visit.
- As an Owner, I want to manually record a standalone container return when a customer brings empties back outside of a delivery transaction.
- As an Owner, I want to search the container balance list by customer name so I can quickly find a specific customer's containers.
- As a Kurir/Kasir, I want to record empty containers a customer returns without buying anything, from the same Transaksi Baru overlay I already use.
- As a Kurir/Kasir, I want to see how many containers the customer currently holds while I enter returns, and be warned (not blocked) when they return more than they borrowed.
- As any staff, I want to see a customer's container history — every loan and return with its date, staff, location and running balance.

### 12.2 Functional Requirements

**FR-CON-001 — Container loan at transaction creation**
Handled by FR-TXN-001: for each `refillable` product sold in a transaction that has a named customer, a `ContainerLoans` record with **positive** `quantity` (= qty sold) is created automatically, and a `dispatch` `StockMovements` record is created to track the filled stock leaving the source location. This establishes the baseline of how many filled containers left our possession; subsequent return records (negative quantities) reduce this baseline to arrive at the net outstanding balance.

**FR-CON-002 — Container return during transaction**
On **Langkah 2** of the transaction form (toggle **Kontainer Kosong**), staff can optionally record empty containers received in the same visit for **any active refillable product**, independent of what is in the cart. For a refillable product in the cart the quantity follows the quantity sold (one empty per filled container — the usual exchange) until the user edits that row; editing it keeps the typed value. The input has **no maximum constraint** — customers may return more empties than the current delivery (e.g. returning containers from a previous visit). For each return entry a `receive` `StockMovements` record (`container_status = 'empty'`) at the source location is created and, when a customer is selected, a `ContainerLoans` record with **negative** `quantity` (= qty returned); both are linked to the transaction. Without a customer (anonymous sale, FR-TXN-012) only the stock movement is created.

**FR-CON-003 — Standalone container return**
When a customer drops off empties without making a purchase, any staff role records it from the transaction overlay (FR-CON-008). The Owner's **+ Kontainer Manual** form on the Stock page Kontainer tab (FR-CON-006, `POST /api/container-loans/bulk`) remains available for manual corrections in either direction and either container status.

**FR-CON-004 — Outstanding net per customer**
Computed: `SUM(ContainerLoans.quantity WHERE customer AND product)`. The result can be positive, zero, or negative (see §12.0). Shown on the Kontainer tab and on the customer detail page.

**FR-CON-005 — Container loans tab in StockPage**
Owner can view **all** customers with a non-zero net container balance via the **"Kontainer"** tab in the Stock page. The tab is split into two visual sections:
- **Net > 0 (orange/amber):** Customer holds our unreturned containers — show "[CustomerName] masih memegang [N] kontainer kami" with a "Catat Pengembalian" inline form.
- **Net < 0 (blue/info):** We hold customer's excess empties — show "[N] kontainer milik [CustomerName] ada di truk — kembalikan saat pengiriman berikutnya." No standalone action button; resolved via the next delivery transaction.

The customer list can be filtered by name via the search input described in **FR-CON-007**.


---

**FR-CON-006 — Standalone Container Loan Input**

Owner can manually record container loans or returns without going through a transaction. This handles cases where a customer picks up or returns containers outside the normal delivery flow.

**Trigger:** "+ Kontainer Manual" button in the **Kontainer** tab header. Clicking it expands an inline form below the button.

**Direction toggle (pill):**
- **"Pinjam ke Pelanggan"** — owner lends containers to the customer (qty stored as positive)
- **"Terima dari Pelanggan"** — owner receives containers back (qty stored as negative; service applies sign automatically)

UI always shows quantity as a positive number; sign is applied by the service.

**Form fields:**
- **Pelanggan** (required) — customer selector (active customers only)
- **Lokasi** (required) — location selector (active locations only); shared across all items; determines which stock location is affected
- **Produk rows** (at least one required) — each row has: product selector (refillable only) + Status Kontainer (Terisi/Kosong) + positive quantity
- **+ Tambah Produk** button to add more rows
- **Catatan** (optional) — shared note for all items

**Submit:** Calls `POST /api/container-loans/bulk`. On success: form collapses, Kontainer tab data reloads.

**Stock movement side-effect:** For each item, one `StockMovement` of type `Adjustment` is created in the same DB transaction. All movements share a `BatchId` and each movement references its parent `ContainerLoan` via `container_loan_id` for reversal integrity. Direction: lending to customer (`qty > 0`) → `FromLocationId = locationId` (stock leaves); receiving from customer (`qty < 0`) → `ToLocationId = locationId` (stock arrives).

**Endpoint:** `POST /api/container-loans/bulk` — owner only.

---

**FR-CON-007 — Pencarian Pelanggan pada Tab Kontainer**

The **Kontainer** tab in `StockPage` (owner only) provides a search input above the container balance list to filter customers by **name** (case-insensitive substring) — the same interaction pattern as FR-CST-009 on the Customers page.

- Filter diterapkan **client-side** terhadap entri net yang sudah diagregasi dari `GET /api/container-loans`; endpoint tidak berubah dan tidak ada parameter query baru.
- **Hanya nama pelanggan** yang dicocokkan. Nomor telepon **tidak** difilter karena `ContainerLoanResponse` tidak memuat field telepon dan FR ini tidak menambah field API — perbedaan yang disengaja dari FR-CST-009.
- Berlaku untuk **kedua** seksi: **Net > 0** ("Pelanggan memegang kontainer kami") dan **Net < 0** ("Kontainer pelanggan ada di kami"). Filter dijalankan **setelah** agregasi net per pelanggan + produk, sehingga angka net yang ditampilkan tidak berubah.
- Placeholder input: `"Cari nama pelanggan..."`.
- Input pencarian hanya dirender ketika tab memiliki minimal satu entri dengan net ≠ 0 (yaitu ketika daftar tidak kosong).
- Jika tidak ada pelanggan yang cocok, tampilkan empty state `"Tidak ada pelanggan yang ditemukan."` dan sembunyikan kedua seksi; judul seksi yang tidak memiliki hasil juga tidak dirender.
- Menghapus teks pencarian mengembalikan seluruh daftar.
- Teks pencarian tidak direset ketika data kontainer dimuat ulang (mis. setelah submit form Kontainer Manual) maupun saat berpindah tab.
- Selector pelanggan pada form **+ Kontainer Manual** (FR-CON-006) **tidak** terpengaruh filter ini — tetap menampilkan seluruh pelanggan aktif.
- Tanpa perubahan backend/API.

---

**FR-CON-008 — Pengembalian/Peminjaman Kontainer Kosong tanpa Penjualan**

Kurir, kasir, dan owner dapat mencatat kontainer kosong yang diserahkan pelanggan **tanpa membeli apa pun**, melalui overlay **Transaksi Baru** yang sama (FR-TXN-001).

- **Alur:** Langkah 1 pilih pelanggan (wajib — pengembalian tanpa penjualan selalu memerlukan pelanggan) → Langkah 2 buka toggle **Kontainer Kosong**, isi jumlah per produk, biarkan keranjang kosong → tombol **"Lanjut: Pengembalian Kontainer"** → Langkah 3 **"Pengembalian — {pelanggan}"**: ringkasan pelanggan, lokasi, produk × jumlah beserta saldo setelah pengembalian, peringatan lunak FR-CON-009, Catatan (opsional), tombol **"Simpan Pengembalian"**. Tidak ada bagian pembayaran.
- **Lokasi:** sama dengan transaksi — kurir → kendaraan yang ditugaskan kepadanya, kasir → gudang, owner → lokasi pilihan pada Langkah 2.
- **Tidak berlaku** saat memproses penugasan (FR-TXN-018); penugasan tetap memerlukan item.
- **Penyimpanan (atomik):** per produk satu `ContainerLoans` (`quantity = −N`, `transaction_id = null`, `created_by` = staf, `note`) dan satu `StockMovements` (`movement_type = 'receive'`, `container_status = 'empty'`, `to_location_id` = lokasi, `container_loan_id` = pinjaman tersebut). Seluruh baris dari satu pengiriman berbagi satu `batch_id`. Tidak ada `Transactions` maupun `Payments`, sehingga omzet, jumlah transaksi, rincian metode pembayaran, dan arus kas tidak terpengaruh.
- **Pengenal:** pengembalian tanpa penjualan = pergerakan `receive` + `empty` dengan `container_loan_id` terisi dan `transaction_id` kosong. Form manual owner (FR-CON-006) memakai `adjustment`, sehingga keduanya tidak pernah tercampur.
- **Daftar:** `GET /api/container-returns?date=YYYY-MM-DD` (default hari ini WIB; kurir/kasir hanya miliknya sendiri, owner semua), dikelompokkan per `batch_id`, terbaru di atas. Halaman Transaksi menggabungkannya ke daftar tanggal terpilih (§10.4).
- **Pembatalan (owner saja):** tombol **"Batalkan"** pada kartu memanggil `POST /api/stock/movements/{movement_id}/reverse` (pembalikan batch FR-STK-017): pergerakan asli diberi `is_reversed`, pergerakan kompensasi dibuat, dan pinjaman tertaut ditandai `is_reversed` di dalam transaksi DB yang sama. Dialog: `"Batalkan pengembalian kontainer ini? Stok kosong di lokasi dan saldo kontainer pelanggan akan dikembalikan."` Pembatalan yang sama juga tersedia dari Riwayat stok.
- **Tutup Kas (FR-STL-006):** pinjaman negatif ini terhitung sebagai "kontainer kembali" milik staf pencatat pada harinya. Saat FR-STL digabungkan, endpoint ini wajib tunduk pada Gerbang A/B dan membuat baris harian (FR-STL-001/002) seperti pembuatan transaksi.
- **Endpoint:** `POST /api/container-returns` (semua staf) dengan `{ customer_id, location_id, items: [{ product_id, quantity }], note? }` → `201` objek pengembalian; `400` dengan pesan untuk pelanggaran VAL-CON-006–011.

---

**FR-CON-009 — Saldo Kontainer Pelanggan & Peringatan Lebih-Kembali**

- Saat pelanggan dipilih, overlay transaksi memuat `GET /api/customers/{id}/container-loans`, yang kini terbuka untuk **semua staf** (pelanggan konfidensial → `404` untuk non-owner) dan mengecualikan pinjaman `is_reversed`. Dashboard (FR-DSH-014) sudah menampilkan saldo yang sama ke semua peran.
- Setiap baris pada toggle Kontainer Kosong menampilkan saldo saat ini: `"Pelanggan memegang N {satuan}"` (net > 0), `"N {satuan} milik pelanggan ada di kami"` (net < 0), atau `"Saldo kontainer 0"`.
- Saldo setelah kunjungan = saldo saat ini + jumlah refillable terjual di keranjang − kontainer kosong diterima. Bila hasilnya < 0, baris tersebut dan Langkah 3 menampilkan peringatan lunak `"Melebihi pinjaman — N {satuan} akan tercatat sebagai kontainer milik pelanggan."` Pengiriman **tidak** diblokir: net < 0 adalah keadaan sah (§12.0, FR-CON-002).
- Penjualan tanpa pelanggan tidak memiliki saldo maupun peringatan.

---

**FR-CON-010 — Riwayat Kontainer per Pelanggan**

Modal **Pergerakan Stok** (FR-CST-011) mendapat bagian **"Riwayat Kontainer"** di bawah ringkasan produk, memakai periode, tanggal jangkar, dan rentang kustom yang sama.

- **Saldo per produk:** saldo awal (sebelum periode) → saldo akhir (akhir periode), untuk setiap produk yang memiliki saldo atau peristiwa.
- **Peristiwa:** setiap pinjaman/pengembalian di dalam periode, terbaru di atas, berisi tanggal-waktu, produk, jumlah bertanda (`+N` dipinjamkan berwarna amber, `−N` dikembalikan berwarna hijau), sumber (**Transaksi** / **Pengembalian** / **Manual**), staf, lokasi, catatan, dan **saldo setelah** peristiwa untuk produk itu.
- **Aturan hitung:** hanya pinjaman efektif — `is_reversed = false` dan bukan milik transaksi yang dibatalkan — sehingga saldo berjalan selalu sama dengan saldo net FR-CON-004 dan transaksi yang dibatalkan tidak menampilkan baris kompensasinya. Peristiwa dengan waktu yang sama diurutkan pinjaman (+) sebelum pengembalian (−).
- **Sumber & lokasi:** `transaction_id` terisi → **Transaksi** (lokasi transaksi); tanpa transaksi dengan pergerakan `receive` tertaut → **Pengembalian** (FR-CON-008, lokasi tujuan); selain itu → **Manual** (FR-CON-006, lokasi dari pergerakan tertaut bila ada).
- **Akses:** semua peran; pelanggan konfidensial → `404` untuk non-owner. Dimuat saat modal dibuka dan saat periode berubah; tanpa polling.
- **Empty state:** `"Belum ada riwayat kontainer pada periode ini."` · Gagal: `"Gagal memuat riwayat kontainer."`
- **Endpoint:** `GET /api/customers/{id}/container-history` dengan `period`, `date`, `start_date`, `end_date` (aturan sama dengan FR-CST-011) → `{ customer_id, customer_name, period, start_date, end_date, products: [{ product_id, product_name, product_unit, opening_balance, closing_balance }], events: [{ id, created_at, product_id, product_name, product_unit, quantity, source, transaction_id, location_name, staff_name, note, balance_after }] }` dengan `source` = `transaction` / `return` / `manual`.

---

**FR-CON-011 — Konsistensi Riwayat Kontainer**

- **Riwayat stok (FR-STK-008):** `customer_name` diisi untuk setiap pergerakan yang terkait transaksi berpelanggan atau `ContainerLoan`, dan rute ditampilkan sebagai `{lokasi asal atau pelanggan} → {lokasi tujuan atau pelanggan}` — mis. `"Toko Bu Ani → Truk Andi"` untuk kontainer kosong yang diterima. Respons menambah `transaction_id`.
- **Pembalikan (FR-STK-017):** pergerakan dengan `transaction_id` tidak dapat dibatalkan dari Riwayat (`"Pergerakan ini bagian dari transaksi. Batalkan transaksinya."`) dan tombolnya disembunyikan; sebelumnya kontainer kosong pada transaksi dapat dibalik di sana tanpa membalik pinjamannya. Penandaan `ContainerLoan` sebagai `is_reversed` kini terjadi di dalam transaksi DB yang sama dengan pergerakan kompensasi.
- **Pergerakan Stok per pelanggan (FR-CST-011):** pergerakan tanpa transaksi diatribusikan lewat `ContainerLoan.customer_id`, sehingga pengembalian FR-CON-008 terhitung sebagai **Dikembalikan**. Pinjaman manual owner (`adjustment`) tetap tidak terhitung.
- **Detail transaksi (FR-TXN-008):** menampilkan kontainer kosong yang diterima.

---

### 12.3 Validation Rules

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-CON-001 | `product_id` | Required, `refillable` products only | `"Hanya produk refillable yang bisa dipinjamkan."` |
| VAL-CON-002 | `customer_id` | Required, active customer | `"Pelanggan wajib dipilih."` |
| VAL-CON-003 | `quantity` | Required, non-zero integer | `"Jumlah wajib diisi dan tidak boleh nol."` |
| VAL-CON-004 | `location_id` | Required, active location | `"Lokasi tidak valid."` |
| VAL-CON-005 | `container_status` | Required per item, must be `filled` or `empty` | `"Status kontainer harus 'filled' atau 'empty' untuk pinjaman kontainer."` |
| VAL-CON-006 | `items` (pengembalian, FR-CON-008) | Minimal satu item | `"Tambahkan minimal satu kontainer kosong."` |
| VAL-CON-007 | `items[].product_id` (pengembalian) | Produk `refillable` aktif; tidak boleh duplikat | `"Kontainer kosong hanya berlaku untuk produk refillable yang aktif."` / `"Produk tidak boleh duplikat."` |
| VAL-CON-008 | `items[].quantity` (pengembalian) | Bilangan bulat ≥ 1 | `"Jumlah kontainer minimal 1."` |
| VAL-CON-009 | `location_id` (pengembalian) | Lokasi aktif; kurir → kendaraan yang ditugaskan kepadanya; kasir → gudang; owner → lokasi aktif mana pun | `"Lokasi tidak valid."` / `"Lokasi tidak valid untuk peran Anda."` |
| VAL-CON-010 | `customer_id` (pengembalian) | Pelanggan aktif; non-owner tidak dapat memakai pelanggan konfidensial | `"Pelanggan tidak valid."` |
| VAL-CON-011 | `note` (pengembalian) | Opsional, maks. 255 karakter | `"Catatan tidak boleh lebih dari 255 karakter."` |

### 12.4 UI Behavior

- **Transaction form Langkah 2 — toggle "Kontainer Kosong":** one row per active refillable product (search input `"Cari produk..."`) with a −/input/+ control, the customer's balance line (FR-CON-009) and an inline amber over-return warning. Hint above the list: `"Bisa lebih dari jumlah yang dijual jika pelanggan memberikan kontainer ekstra."` Anonymous sale: info banner `"Tanpa pelanggan, kontainer kosong hanya menambah stok kosong dan hanya dapat dicatat bersama penjualan."` No maximum constraint.
- **Transaction form Langkah 3:** with a sale — read-only "Kontainer Kosong Diterima" block in the summary; without a sale — the return confirmation screen of FR-CON-008 (title `"Pengembalian — {pelanggan}"`).
- **Transaction list — Pengembalian Kontainer cards:** see §10.4.
- **Pergerakan Stok modal — "Riwayat Kontainer":** see FR-CON-010.
- **StockPage Kontainer tab (Owner only):**
  - **Customer search:** input pencarian di atas daftar (`"Cari nama pelanggan..."`) memfilter grup pelanggan berdasarkan nama (lihat FR-CON-007); input hanya tampil bila tab memiliki minimal satu entri net ≠ 0.
  - **Positive-net rows (orange):** "[CustomerName] memegang [N] kontainer kami" — inline "Catat Pengembalian" form with qty input and confirm button.
  - **Negative-net rows (blue):** "[abs(N)] kontainer milik [CustomerName] ada di truk kami — kembalikan saat pengiriman berikutnya." No action button.
  - Rows are grouped by customer; each product is a separate row.
- **Customer detail — loans section:** Outstanding net per product; "Catat Pengembalian Kontainer" button.
- **Empty state (Kontainer tab — no search match):** `"Tidak ada pelanggan yang ditemukan."`
- **Empty state (Kontainer tab):** `"Tidak ada transaksi kontainer aktif."`

---

## 13. Module: Dashboard (FR-DSH)

**Accessible by:** All authenticated roles (owner, kasir, kurir). Kasir and kurir see a user-scoped view; certain owner-only sections are hidden.

### 13.1 User Stories

- As an Owner, I want to see today's full business summary at a glance.
- As an Owner, I want to see a weekly bar chart of revenue so I can track performance over the week.
- As an Owner, I want to filter the dashboard by a selected date so I can review historical summaries.
- As an Owner, I want the dashboard to refresh automatically so I see live activity.
- As a Kasir or Kurir, I want to see my own today's performance (revenue and transaction count) so I can track my activity.
- As a Kasir or Kurir, I want to see the store's low-stock count and warehouse inventory so I can act on stock issues.
- As a Kasir or Kurir, I want to see the store's customer debt summary so I know which customers owe money.
- As any staff, I want to see which customers still hold our containers so I can follow up.
- As any staff, I want to see which customers' containers we still hold so I know what to send back on the next delivery.
- As an Owner, I want to see how much each staff member collected per payment method so I can reconcile cash, transfers and QRIS.
- As any staff, I want to view the store's stock movement report per day, week, month, year or a custom range — without disturbing the rest of the dashboard.

### 13.2 Functional Requirements

**FR-DSH-001 — Polling**
Polls `GET /api/dashboard` every **5 seconds** when active. Pauses on hidden tab.

**FR-DSH-002 — Summary statistics**
- Pendapatan hari ini (sum of `paid_amount` from transactions today)
- **The Pendapatan card is clickable** — activating it (click, or Enter/Space since the card is exposed as `role="button"` with `tabIndex=0`) opens the **"Rincian Metode Pembayaran"** modal (FR-DSH-013), which breaks the revenue down per payment method and — for the owner — per staff member within each method (FR-DSH-015).
- Total pembelian dari vendor hari ini (sum of `purchase_cost` from `receive` movements today)
- Pembayaran hutang diterima hari ini (sum of `DebtPayments.amount` recorded today)
- Produk stok rendah (warehouse stock ≤ 5 units)
- Pendapatan hari sebelumnya (`previous_day_revenue`) — included in API response for revenue % delta computation on the frontend

**FR-DSH-003 — Recent transactions**
10 most recent transactions: waktu, pelanggan, staff, tipe, total, status badge, lunas/utang indicator.

**FR-DSH-004 — Warehouse stock summary**
Current warehouse stock for all active products. Shown store-wide to all roles.

**FR-DSH-005 — Role-scoped access** *(updated by FR-DSH-011)*
All authenticated roles may access `/dashboard`. Kasir and kurir see a user-scoped view (see FR-DSH-011). The previous redirect behaviour (kurir and kasir sent to `/transactions` on navigation to `/dashboard`) is removed; the Bottom Navigation bar now includes a Dashboard item as the first entry for kasir and kurir.

**FR-DSH-006 — Date filter**
The dashboard shall include a date picker that controls which date's data is displayed across all summary statistics and the weekly bar chart. Default value is today's date. When the Owner changes the selected date:
- Summary statistics (FR-DSH-002) recalculate for the selected date
- The weekly bar chart (FR-DSH-007) shifts its 7-day window to end on the selected date
- Recent transactions (FR-DSH-003) show the 10 most recent transactions on or before the selected date
- The API accepts an optional `date` query parameter (ISO 8601 date string, e.g. `2026-05-07`); when omitted, defaults to the server's current date in WIB (UTC+7)

**FR-DSH-007 — Weekly bar chart**
The dashboard shall display an interactive bar chart (Chart.js via `react-chartjs-2`) showing daily revenue (sum of `paid_amount`) for the 7-day window ending on the selected date (inclusive). Each bar represents one day. The chart data is included in the `GET /api/dashboard?date=YYYY-MM-DD` response as a `weekly_chart` array of 7 objects: `{ date, revenue, transaction_count, purchase_cost }`, ordered oldest to newest.

Each bar is **clickable**: clicking a bar opens an inline detail panel below the chart showing that day's revenue, transaction count, purchase cost, and average revenue per transaction. Clicking the same bar again or the ✕ button closes the panel. Changing the date filter closes any open detail panel.

**FR-DSH-008 — Clickable recent transaction rows**
Each row in the Transaksi Terkini section shall be tappable/clickable. Tapping a row opens a **Detail Transaksi** modal showing: transaction type, status badge, date/time, customer name (if any), stock location, payment method, dibuat oleh, optional notes, item list (product, qty × unit price, subtotal), total, paid amount, and outstanding debt (if any). The modal is identical in content to the transaction detail view in the Transactions page. The full `Transaction` object is fetched via `GET /api/transactions/{id}` on row click (lazy load).

**FR-DSH-009 — Hutang Pelanggan section**
The dashboard shall include a **"Hutang Pelanggan"** section positioned below Transaksi Terkini and above Stok Gudang. This section lists all active customers with `outstanding_debt > 0`, sorted by debt amount descending. Each row shows: customer name (left) and outstanding debt in danger red (right). This section is **not affected by the date filter** — it always shows the current live state of customer debts (same behavior as the Stok Gudang section). The data is served in the `GET /api/dashboard` response as a `customer_debts` array: `[{ customer_id, customer_name, outstanding_debt }]`. Empty state: `"Tidak ada hutang pelanggan aktif."`

**FR-DSH-010 — Pendapatan per Staf pie chart** *(owner only)*
The dashboard shall include a **"Pendapatan per Staf"** section positioned immediately below "Pendapatan 7 Hari" and above "Transaksi Terkini". This section shows a pie chart breaking down revenue (`paid_amount`) by the staff member who created each completed transaction for the selected date. Only transactions with `status = 'completed'` are counted. Each slice corresponds to one staff member; the legend displays each staff name alongside their percentage share of total revenue. The tooltip on hover shows the formatted Rupiah amount and percentage. Staff members with zero revenue for the selected date are excluded from the chart. Empty state (no completed transactions at all): `"Tidak ada data pendapatan untuk hari ini."` The data is served in the `GET /api/dashboard` response as a `staff_revenue` array: `[{ staff_id, staff_name, revenue, transaction_count }]`, sorted by revenue descending. **This section is hidden for kasir and kurir; `staff_revenue` is always returned as an empty array for non-owner callers.**

**FR-DSH-011 — Role-based dashboard access and user-scoped stats**
The dashboard is accessible to all authenticated roles (owner, kasir, kurir). For **kasir and kurir**, the following rules apply:

*Server-side scoping (backend):*
- `today_revenue` — sum of `paid_amount` from the caller's own completed transactions on `date` (`Transaction.StaffId = caller.userId`).
- `today_transactions` — count of the caller's own completed transactions on `date`.
- `today_purchase_cost` — sum of `purchase_cost` from stock movements created by the caller on `date` (`StockMovement.CreatedBy = caller.userId`).
- `today_debt_collected` — sum of debt payments recorded by the caller on `date` (`DebtPayment.CreatedBy = caller.userId`).
- `previous_day_revenue` — same scoping as `today_revenue` but for the previous day.
- `weekly_chart` — each entry's `revenue`, `transaction_count`, and `purchase_cost` are scoped to the caller's own records for that day.
- `recent_transactions` — filtered to the caller's own transactions on `date`.
- `staff_revenue` — always an empty array for kasir/kurir.
- `low_stock_count`, `total_outstanding_debt`, `warehouse_stock`, `customer_debts` — always store-wide (same for all roles).

*Frontend-side hiding:*
- **Biaya Pembelian stat card** — hidden for kasir and kurir.
- **Biaya Pembelian row in the bar chart detail panel** — hidden for kasir and kurir.
- **Pendapatan per Staf section** — hidden for kasir and kurir (FR-DSH-010).

*Navigation:*
- `/dashboard` route is accessible to `['owner', 'kasir', 'kurir']`.
- Bottom Navigation for kasir and kurir gains a **Dashboard** item as the first entry (was 4 items; now 5).

**FR-DSH-012 — Stock Movement Summary ("Pergerakan Stok", period filter)**
The dashboard shall include a **"Pergerakan Stok"** section positioned above "Stok Gudang". It shows per-product **sold** and **received** totals across the whole store for a **period chosen inside the section itself**. This section is visible to all roles (store-wide, not user-scoped).

**Period filter (scoped to this section only):** the section carries its own period control — a row of pill tabs **Harian**, **Mingguan**, **Bulanan**, **Tahunan** and **Kustom** — defaulting to **Harian**. Changing it affects **only this section**; every other dashboard section keeps using the shared date picker (FR-DSH-006). The shared date picker remains the **anchor** for the presets:
- **Harian** — the selected date.
- **Mingguan** — the calendar week **Senin–Minggu** containing the selected date.
- **Bulanan** — the calendar month containing the selected date (1st → last day).
- **Tahunan** — the calendar year containing the selected date (1 Jan → 31 Dec).
- **Kustom** — the two dates typed in the **Dari** and **Sampai** inputs (inclusive).

Changing the shared date picker re-anchors the selected preset. Selecting **Kustom** pre-fills both inputs with the range currently in effect; both inputs are capped at today (WIB). The resolved range is always rendered as a caption under the tabs (`18 Sep 2026`, `14 – 20 Sep 2026`, `September 2026`, `2026`). An incomplete, inverted or future-dated custom range issues **no request** and replaces the caption with its validation message. Switching the period closes an open detail modal. All ranges are inclusive and resolved in WIB (UTC+7).

**Definitions (applied to the whole resolved range):**
- **Terjual (Sold):** `dispatch` movements only.
  - Refillable products → only movements where `container_status = 'filled'` (filled containers dispatched to customers = units sold).
  - Simple products → all dispatch movements regardless of container status.
- **Diterima (Received):** Inbound movements only (`to_location_id IS NOT NULL AND from_location_id IS NULL`).
  - Refillable products → only movements where `container_status = 'filled'` (filled stock arriving at any location).
  - Simple products → all inbound movements.
- **Excluded:** Transfer, defect, production, and adjustment movement types are not counted in either dimension. Cancelled movements (`is_reversed = true` or `is_reversal = true`) are excluded.
- Products with both `total_sold = 0` and `total_received = 0` are omitted from the list.

**Detail modal:** Clicking a product row opens a modal titled **"Pergerakan Stok — {productName}"** showing the resolved period as a caption and a per-staff sold/received summary table totalled over that period. The table groups the period's movements for that product by `created_by_name`, computing each staff member's sold and received totals using the same definitions above. Rows are sorted by sold descending. The data comes from `GET /api/stock/movements` with `start_date`, `end_date` and `product_id` — the range supersedes `date`, and the product filter keeps a yearly payload small.

**Backend:** new endpoint `GET /api/dashboard/stock-summary` with query params `period` (`day` | `week` | `month` | `year` | `custom`), `date` (anchor; defaults to today WIB) and `start_date` plus `end_date` (both required when `period = 'custom'`; an omitted `period` with both bounds supplied is treated as `custom`). Response: `{ period, start_date, end_date, items[] }` where `items` is `[{ product_id, product_name, product_unit, product_category, total_sold, total_received }]` sorted alphabetically by product name and empty when the range has no activity. Invalid input returns `400` with a message. `daily_stock_summary` is **no longer part of `GET /api/dashboard`**; the section polls the new endpoint independently, so changing the period never refetches the other sections. Per-customer variant: **FR-CST-011** (Customers page) reuses the same period resolver (`StockPeriodRange`) and the same pill/caption UI, but scopes the numbers to one customer and swaps "Diterima" for "Dikembalikan" (empties handed back by that customer).

**FR-DSH-013 — Rincian Metode Pembayaran (modal)**
The **"Pendapatan"** stat card on the Dashboard is clickable (FR-DSH-002) and opens a modal titled **"Rincian Metode Pembayaran"**. The card is exposed as `role="button"` with `tabIndex=0` and a pointer cursor, so it can also be activated with Enter or Space.

The modal displays exactly **three cards**, one per payment method, in the fixed order **Tunai** (`cash`) → **Transfer** (`transfer`) → **QRIS** (`qris`). Each card shows the method icon, the localized label, the aggregated amount (`formatCurrency`) and the transaction count rendered as `"{N} transaksi"`. Methods with no transactions in scope are **still rendered** with `amount = 0` and `count = 0` — the card set is fixed and never filtered.

Only transactions with `status = 'completed'` on the **selected dashboard date** contribute; the amount is the sum of their `paid_amount`. **Role scoping** follows FR-DSH-011: the Owner sees the store-wide breakdown, while Kasir and Kurir see the breakdown of their own transactions only. All roles may open and view the modal.

Dismissal: the "Tutup" button, the ✕ button, clicking the overlay, or pressing Esc. The modal renders from the `payment_method_breakdown` array already returned by `GET /api/dashboard` — **no new endpoint and no extra fetch**.

**FR-DSH-015 — Rincian Pendapatan per Staf per Metode Pembayaran**
Each method card of the "Rincian Metode Pembayaran" modal (FR-DSH-013) shall additionally show a **per-staff income breakdown** for that payment method.

- The card renders one row per staff member who created at least one completed transaction with that payment method on the selected date. Each row shows the **staff name** (left) and the **amount + transaction count** (right, `"{formatCurrency(amount)} · {N} trx"`), with a thin **proportion bar** underneath whose width is `staff.amount ÷ card.amount`.
- Rows are sorted by `amount` **descending**, then by staff name ascending.
- The rows are **read-only**: no navigation, no action button, no tap target.
- When the method has no transactions in scope, the card shows the muted empty state `"Belum ada transaksi"` instead of staff rows.
- **Owner only.** The backend returns `staff` as an **empty array for kasir and kurir** (mirroring the FR-DSH-010 convention for `staff_revenue`), and the frontend additionally gates rendering on the caller's role, so kasir/kurir never see the per-staff list.
- **Backend:** each `payment_method_breakdown[]` item is extended with a `staff` array of `{ staff_id, staff_name, amount, count }`. The owner's list is computed by grouping completed transactions on the selected date by payment method + staff. **No new endpoint and no migration.** The four/six summary cards, the FR-DSH-010 "Pendapatan per Staf" pie chart and the date filter are all unaffected — this is additional detail inside the existing modal only.

**FR-DSH-014 — Ringkasan Pinjaman Kontainer ("Kontainer Pelanggan")**
The dashboard shall include a **"Kontainer Pelanggan"** section positioned immediately below "Hutang Pelanggan" (FR-DSH-009) and above "Pergerakan Stok" (FR-DSH-012). It presents the container balance information of the Stock page Kontainer tab (FR-CON-005) as a **read-only accordion**, store-wide for all roles. It is **not date-filtered** — it always shows the current live container balance (same behavior as FR-DSH-009 and FR-DSH-004).

**Aggregation:** net = `SUM(ContainerLoans.quantity)` per customer + product. Loans with `is_reversed = true` are excluded; pairs whose net is `0` are omitted. Only **active** customers (`is_active = true`) are listed — container balances of soft-deleted customers are not shown on the dashboard, consistent with FR-CST-010.

**Sections:** the list is split into two labelled sections, mirroring FR-CON-005:
- **Net > 0 — "Pelanggan memegang kontainer kami":** the customer still holds our unreturned containers (amber).
- **Net < 0 — "Kontainer pelanggan ada di kami":** we hold the customer's excess empty containers and owe them filled containers on the next delivery (blue). A section-level hint reads: `"Kirim kembali sebagai galon terisi di pengiriman berikutnya"`.

**Ordering:** within each section, customers are sorted by their section total (`Σ|net|`) descending, then by customer name; the products inside a customer row are sorted by `|net|` descending, then by product name.

**Backend:** `GET /api/dashboard` response includes a `container_loans` array: `[{ customer_id, customer_name, product_id, product_name, product_unit, net_quantity }]`, returned store-wide for every role. No new endpoint.

### 13.3 UI Behavior

- **Pergerakan Stok section (FR-DSH-012):** Positioned above "Stok Gudang" and the **only** section carrying a period filter. A pill tab row — Harian, Mingguan, Bulanan, Tahunan, Kustom — with the active tab filled in digital violet and exposed through `aria-pressed`; switching it never touches another section. Under the tabs sits the resolved-range caption, or the custom-range validation message in danger red while the range is invalid; the two `Kustom` date inputs ("Dari" and "Sampai", both capped at today WIB) render only for that tab. One row per product with `total_sold > 0 || total_received > 0` for the resolved range, each showing the product name and unit (left) and two chips (right): a red **"Terjual N"** chip when `total_sold > 0` and a green **"Diterima N"** chip when `total_received > 0`. Rows are clickable and open a per-staff detail modal totalled over the same range, repeating the range caption under the modal title. A yearly payload is bounded by the `product_id` filter on the movements endpoint. While a newly selected range loads, the section shows a small spinner; on failure it shows `"Gagal memuat pergerakan stok."`, and the last successful payload renders only while it still matches the selected range. Shown to all roles. Empty states: `"Tidak ada pergerakan stok pada tanggal ini."` for Harian and `"Tidak ada pergerakan stok pada periode ini."` for every other period.
- **Pendapatan stat card (FR-DSH-013):** clickable — `role="button"`, `tabIndex=0`, pointer cursor; Enter/Space also activate it. Opens the **"Rincian Metode Pembayaran"** modal; the card itself keeps showing today's revenue and the revenue % delta.
- **Rincian Metode Pembayaran modal (FR-DSH-013):** one card per payment method — Tunai (green), Transfer (blue), QRIS (orange) — in the fixed order cash → transfer → qris. Each card shows the method icon, the uppercase label, the total amount and `"{N} transaksi"`. Methods with zero transactions still render with `Rp0` / `0 transaksi`. Dismissed via the "Tutup" button, the ✕ button, an overlay click or Esc. Data comes from the existing `payment_method_breakdown` payload — no extra fetch.
- **Per-staff rows inside the modal (FR-DSH-015):** owner only. Inside each method card, below a divider and the `"Per Staf"` label, one row per staff member — name (left), `formatCurrency(amount) · "{N} trx"` (right), and a 4px proportion bar scaled against that method's total; sorted by amount descending. Kasir/kurir see no staff rows. Per-method empty state: `"Belum ada transaksi"`.
- **Layout:** 2×3 stat card grid on mobile (2 columns, 3 rows), wider grid on tablet+. For kasir/kurir the Biaya Pembelian card is hidden, resulting in a 2×2 (or adjusted) grid.
- **Date filter:** Date picker rendered at the top of the dashboard page; defaults to today. Changing the date immediately re-fetches `GET /api/dashboard?date=YYYY-MM-DD` and updates all sections, and it also re-anchors the period preset of the "Pergerakan Stok" section (FR-DSH-012) without changing which period that section has selected. A `"Hari Ini"` shortcut button resets the filter to today.
- **Revenue % delta:** The Pendapatan card displays a secondary line showing `↑ +X%` (green) or `↓ -X%` (red) comparing today's revenue to the previous day (`previous_day_revenue`). Hidden when previous day revenue = 0.
- **Weekly bar chart:** Interactive Chart.js vertical bar chart — 7 bars, one per day; x-axis short day labels (`Sen`, `Sel`, …); y-axis abbreviated IDR; selected-date bar is highlighted with a darker shade; each bar is clickable.
- **Chart detail panel:** Appears inline below the chart when a bar is clicked — shows date, revenue, transaction count, and average per transaction for that day. The **Biaya Pembelian row is hidden for kasir and kurir**. Dismissed by clicking the same bar again or ✕. Resets on date filter change.
- **Stat cards (owner):** Pendapatan, Biaya Pembelian, Pembayaran Hutang Diterima, Total Hutang Pelanggan, Transaksi, Stok Rendah.
- **Stat cards (kasir/kurir):** Pendapatan, Pembayaran Hutang Diterima, Total Hutang Pelanggan, Transaksi, Stok Rendah (Biaya Pembelian hidden).
- **Last updated:** `"Terakhir diperbarui: Xm Xs yang lalu"`
- **Low stock:** Warning badge on products ≤ 5
- **Recent transactions:** 10 rows inline, not paginated; each row is **clickable** to open a Detail Transaksi modal (FR-DSH-008). For kasir/kurir only their own transactions are shown.
- **Customer debt section (FR-DSH-009):** Below Transaksi Terkini; always shows current store-wide state; not date-filtered; sorted by debt descending. Shown to all roles.
- **Container loans section (FR-DSH-014):** Positioned below "Hutang Pelanggan" and above "Pergerakan Stok"; always shows the current store-wide container balance; not date-filtered; shown to all roles. Each section renders one **collapsed row per customer** — tapping the row expands or collapses it to reveal one row per product. Customer row: name (left) plus the summary `"{N} produk · {M} unit"` (N = number of product rows in that section, M = `Σ|net|`) and a chevron rotated 90° when open. Product row: product name and unit (left); net value with unit (right, amber when net > 0, blue when net < 0) followed by the note `"belum dikembalikan"` (net > 0) or `"kontainer mereka ada di kami"` (net < 0). Rows are **read-only** — no tap navigation and no action button; returns are recorded from the transaction overlay (FR-CON-002/008) or the Owner's Stock page Kontainer tab (FR-CON-006). The expand/collapse state is tracked per section and survives the 5-second polling refresh. A section with no customers is not rendered. Empty state (no non-zero net at all): `"Tidak ada transaksi kontainer aktif."`
- **Staff revenue pie chart (FR-DSH-010):** Positioned below "Pendapatan 7 Hari"; filtered by selected date; only completed transactions; staff with revenue = 0 excluded; legend shows name + %; empty state: `"Tidak ada data pendapatan untuk hari ini."` **Hidden entirely for kasir and kurir.**
- **Empty state (chart):** `"Tidak ada data pendapatan untuk minggu ini."`
- **Empty state (transactions):** `"Belum ada transaksi tercatat pada tanggal ini."`

---

## 14. Permission Matrix

| Feature | Owner | Kurir | Kasir |
|---|---|---|---|
| Login / Logout | ✅ | ✅ | ✅ |
| **Users** — Manage | ✅ | ❌ | ❌ |
| **Locations** — Manage | ✅ | Lihat kendaraan sendiri | ❌ |
| **Products** — Manage | ✅ | ❌ | ❌ |
| **Products** — View (forms) | ✅ | ✅ | ✅ |
| **Customers** — Manage | ✅ | ✅ | ✅ |
| **Customers** — Pricing | ✅ | ❌ | ❌ |
| **Customers** — Bulk pricing adjustment (FR-CST-012) | ✅ | ❌ | ❌ |
| **Customers** — View (forms) | ✅ | ✅ | ✅ |
| **Customers** — Stock movement summary (FR-CST-011) | ✅ | ✅ | ✅ |
| **Stock** — View warehouse | ✅ | ✅ | ✅ |
| **Stock** — View own truck | ✅ | ✅ | ❌ |
| **Stock** — View other trucks | ✅ | ❌ | ❌ |
| **Stock** — Receive / defect | ✅ | ❌ | ❌ |
| **Stock** — Truck load / return | ✅ | ✅ | ❌ |
| **Stock** — Vendor Exchange | ✅ | ✅ | ❌ |
| **Stock** — Movement history | ✅ | ❌ | ❌ |
| **Transactions** — View all | ✅ | ❌ | ❌ |
| **Transactions** — View own | ✅ | ✅ | ✅ |
| **Transactions** — Create delivery | ✅ | ✅ | ❌ |
| **Transactions** — Create counter | ✅ | ❌ | ✅ |
| **Transactions** — Create vendor-direct | ✅ | ❌ | ✅ |
| **Transactions** — Cancel own pending | ✅ | ✅ | ✅ |
| **Transactions** — Cancel any / update status | ✅ | ❌ | ❌ |
| **Payments** — View own txn status | ✅ | ✅ | ✅ |
| **Payments** — Add payment on any txn | ✅ | ❌ | ❌ |
| **Payments** — Add payment on own txn | ✅ | ✅ | ✅ |
| **Payments** — Standalone debt payment | ✅ | ❌ | ❌ |
| **Container Loans** — View Stock page Kontainer tab / manual input (FR-CON-006) | ✅ | ❌ | ❌ |
| **Container Loans** — Return without a sale (FR-CON-008) | ✅ | ✅ | ✅ |
| **Container Loans** — Cancel a return without a sale | ✅ | ❌ | ❌ |
| **Container Loans** — Customer balance & history (FR-CON-009/010) | ✅ | ✅ | ✅ |
| **Container Loans** — View summary (Dashboard section, FR-DSH-014) | ✅ | ✅ | ✅ |
| **Container Loans** — Return during transaction | ✅ | ✅ | ✅ |
| **Expenses** — Manage (Arus Kas page, FR-CSH-006) | ✅ | ❌ | ❌ |
| **Expenses** — Record / edit / delete own (Tutup Kas page, FR-STL-014; limited categories and dates) | ✅ (via Arus Kas) | ✅ | ✅ |
| **Dashboard** | ✅ (full view) | ✅ (user-scoped, owner-only sections hidden) | ✅ (user-scoped, owner-only sections hidden) |

---

## 15. Data Validation Reference

| Entity | Field | Type | Constraints | Required |
|---|---|---|---|---|
| User | `name` | VARCHAR(100) | max 100 | Yes |
| User | `username` | VARCHAR(50) | unique, alphanumeric + underscore | Yes |
| User | `password` | — | min 8 chars | Yes on create |
| User | `role` | ENUM | `owner`, `kurir`, `kasir` | Yes |
| Location | `name` | VARCHAR(100) | max 100 | Yes |
| Location | `type` | ENUM | `warehouse`, `vehicle` | Yes |
| Location | `assigned_to` | UUID | active user (owner or kurir); required if vehicle | Conditional |
| Product | `name` | VARCHAR(100) | max 100 | Yes |
| Product | `category` | ENUM | `simple`, `refillable` | Yes |
| Product | `production_type` | ENUM | `purchased`, `selfproduced`; required if refillable | Conditional |
| Product | `type` | ENUM | `air`, `gas` | Yes |
| Product | `unit` | VARCHAR(20) | max 20 | Yes |
| Product | `base_price` | DECIMAL(15,2) | positive | Yes |
| Customer | `name` | VARCHAR(100) | max 100 | Yes |
| Customer | `phone` | VARCHAR(20) | max 20, digits/spaces/+/-; optional | No |
| Customer | `address` | TEXT | max 500 | No |
| CustomerPricing | `custom_price` | DECIMAL(15,2) | positive | No |
| StockMovement | `product_id` | UUID | active product | Yes |
| StockMovement | `movement_type` | ENUM | `receive`, `transfer`, `dispatch`, `defect` | Yes |
| StockMovement | `container_status` | ENUM | `filled`/`empty` (refillable) or `na` (simple) | Yes |
| StockMovement | `quantity` | INT | positive, min 1 | Yes |
| StockMovement | `purchase_cost` | DECIMAL(15,2) | positive; required for vendor exchange; on the Tukar Agent form derived from `harga beli satuan × Jumlah Terisi Diterima` (manual override allowed) | Conditional |
| StockMovement | `note` | TEXT | max 255; required for defect | Conditional |
| Transaction | `transaction_type` | ENUM | `delivery`, `counter`, `vendor_direct` | Yes |
| Transaction | `customer_id` | UUID | active customer | Yes |
| Transaction | `items` | Array | min 1 | Yes |
| Transaction | `payment_method` | ENUM | `cash`, `transfer`, `qris` | Yes |
| Transaction | `paid_amount` | DECIMAL(15,2) | 0 ≤ paid_amount ≤ total_amount | Yes |
| Transaction | `notes` | TEXT | max 500 | No |
| TransactionItem | `quantity` | INT | positive, min 1 | Yes |
| Payment | `amount` | DECIMAL(15,2) | positive, ≤ remaining unpaid | Yes |
| Payment | `reference_no` | VARCHAR(100) | max 100 | No |
| DebtPayment | `customer_id` | UUID | active customer | Yes |
| DebtPayment | `amount` | DECIMAL(15,2) | positive | Yes |
| DebtPayment | `reference_no` | VARCHAR(100) | max 100 | No |
| ContainerLoan | `product_id` | UUID | refillable only | Yes |
| ContainerLoan | `customer_id` | UUID | active customer | Yes |
| ContainerLoan | `quantity` | INT | non-zero integer | Yes |
| Expense | `category` | ENUM | `fuel`, `dues`, `electricity`, `gallon_cap`, `cleaning`, `salary`, `other` (stored as string) | Yes |
| Expense | `description` | VARCHAR(255) | max 255 | Yes |
| Expense | `amount` | DECIMAL(15,2) | positive | Yes |
| Expense | `expense_date` | DATE | business date (WIB); not in the future | Yes |

---

## 16. UI Behavioral Requirements

### 16.1 Global — All Screens Are Mobile-First
All roles (Owner, Kurir, Kasir) use mobile phones as their primary device. No role has a desktop-primary screen. Rules:
- Bottom navigation bar for all roles (max 5 items per role)
- Minimum tap target: **44×44px** for all interactive elements
- Action buttons (Kirim, Simpan, Lanjut) anchored to the bottom of the screen
- All pickers (customer, product, location) use full-screen bottom-sheet modals with search input
- Minimum font size: **16px** for input fields (prevents iOS auto-zoom)
- No horizontal scrolling on any page
- **Logout:** accessible via the `/lainnya` hub page (owner) or the `/profile` page (kurir, kasir); not present in the top navigation bar

### 16.2 Global Loading States
- In-flight requests: spinner/skeleton within the affected component
- First page load: 5 skeleton rows while fetching
- Polling refresh: silent data update, no spinner

### 16.3 Global Error States

| HTTP Status | Behavior |
|---|---|
| 401 | Redirect to login — `"Sesi Anda telah berakhir. Silakan masuk kembali."` |
| 403 | Inline: `"Anda tidak memiliki izin untuk melakukan tindakan ini."` |
| 422 / 400 | Field-level errors inline under each field |
| 500 | Toast: `"Terjadi kesalahan. Silakan coba lagi."` |
| Network error | Toast: `"Tidak dapat terhubung. Periksa koneksi internet Anda."` |

### 16.4 Currency Formatting
All monetary values in IDR via `formatCurrency.js`:
- `1500000` → `Rp1.500.000`
- `1500000.50` → `Rp1.500.000,50`

### 16.5 Date / Time Formatting
- All timestamps in **WIB (UTC+7)**
- List format: `6 Mei 2026, 14:30`
- Relative (dashboard): `"2 menit yang lalu"`, `"1 jam yang lalu"`

### 16.6 PWA — Home Screen Install
- `manifest.json` + service worker via `vite-plugin-pwa`
- App name: `"POS Water & Gas"`
- One-time install prompt banner on first mobile visit: `"Pasang aplikasi ini untuk akses cepat di layar utama Anda."`
- No offline functionality in Phase 1 (deferred to Phase 3)

---

## 17. Non-Functional Requirements

| # | Requirement | Target |
|---|---|---|
| NFR-001 | API response time (list endpoints) | < 500ms under normal load |
| NFR-002 | Stock / dashboard polling interval | 5 seconds active, paused on hidden tab |
| NFR-003 | Concurrent users | 1 Owner + up to 5 Kurir/Kasir |
| NFR-004 | Security | Per ARCHITECTURE.md §7 (OWASP Top 10, JWT, BCrypt, CORS, HTTPS, rate limiting) |
| NFR-005 | Free-tier storage | Within Neon.tech 0.5 GB |
| NFR-006 | Browser support | Chrome for Android (latest) primary; Chrome/Edge desktop secondary |
| NFR-007 | Deployment | Zero-cost: Vercel + MonsterASP.NET + Neon.tech |
| NFR-008 | Mobile UI | All screens: 44px tap target, no horizontal scroll, no iOS auto-zoom |

---

## 18. Settings / Lainnya Navigation (FR-SET)

**FR-SET-001 — Bottom nav label rename**
- The bottom navigation item previously labelled "Pengaturan" (gear icon) is renamed to **"Lainnya"** for all roles that show it (owner).
- The Settings hub page H1 heading changes from "Pengaturan" to "Lainnya".
- Frontend folder renamed: `src/pages/Settings/` → `src/pages/Lainnya/`; files renamed: `SettingsPage.tsx` → `LainnyaPage.tsx`, `SettingsPage.module.scss` → `LainnyaPage.module.scss`.
- The route has been renamed from `/settings` to `/lainnya`; all sub-path active-state logic applies to `/lainnya`.
- The Lainnya hub card list now includes a new **Arus Kas** card (`/cash-flow`) — see FR-CSH.

---

## 19. Debt Payments Enhancements (FR-DBT)

**FR-DBT-001 — Two-tab layout**
- The Debt Payments page (`/debt-payments`) is restructured into two tabs: **"Hutang Aktif"** and **"Riwayat"**.
- The Riwayat tab is lazy-loaded on first open (mirrors FR-TXN-015 / FR-STK-012 pattern).

**FR-DBT-002 — Hutang Aktif tab**
- Lists all active customers (`is_active = true`) whose `outstanding_debt > 0`, sorted by debt descending.
- Each row is a tappable button displaying customer name, phone (if available), and outstanding balance in danger color.
- Tapping a row navigates to the per-customer detail sub-page: `/debt-payments/:customerId`.
- The "+ Catat Pembayaran" button is scoped to this tab (not in the page header).

**FR-DBT-003 — Riwayat tab**
- Displays standalone debt payment records (`DebtPayment` entries) filtered by a date picker.
- Default date = today WIB; date input + conditional "Hari Ini" shortcut button (same pattern as FR-TXN-015).
- Selecting a new date immediately re-fetches the list.

**FR-DBT-004 — Per-customer debt detail sub-page**
- Route: `/debt-payments/:customerId` (owner and kasir roles).
- Page title: customer name; subtitle: "Riwayat Hutang Pelanggan".
- **Outstanding debt banner**: red if `outstanding_debt > 0`; green ("Hutang Lunas") if cleared.
- **Transaksi Pembuat Hutang section**: lists transactions where `total_amount > paid_amount` and status ≠ cancelled for this customer, sorted newest first. Each row shows transaction type badge, date, total / paid / remaining debt amounts.
- **Pembayaran Hutang section**: lists standalone `DebtPayment` records for this customer, sorted newest first. Each row shows amount (green), date, staff name, and optional note.
- "+ Catat Pembayaran" button in header; opens the same create-payment modal as the list page.
- Back button returns to `/debt-payments`.
- New API endpoint: `GET /api/customers/{id}/debt-history` — response: `CustomerDebtHistory` (see §20 types).

**FR-DBT-005 — Dashboard debt rows clickable**
- Each customer row in the Dashboard "Hutang Pelanggan" section is now tappable (role="button", keyboard-accessible via onKeyDown Enter/Space).
- Tapping navigates to `/debt-payments/:customer_id`.
- A right-pointing chevron icon is displayed at the row's trailing edge.

**FR-DBT-007 — Initial customer outstanding debt**
- A customer record may carry an `initial_debt` value (≥ 0, in Rupiah) representing a pre-existing balance brought forward from paper records (one-time migration use).
- The **Owner** can set `initial_debt` when creating a new customer or editing an existing one via the "Saldo Hutang Awal (Rp, opsional)" numeric input in the customer form. The field is hidden from Kasir and Kurir roles.
- `outstanding_debt` is now computed as: `initial_debt + SUM(transactions.debt_amount WHERE status ≠ cancelled) - SUM(debt_payments.amount)`.
- `GET /api/customers/{id}/debt-history` response now includes an `initial_debt` field. The per-customer debt detail page (`CustomerDebtDetailPage`) displays an amber info row "Saldo Awal Hutang" when `initial_debt > 0`.
- Validation: `initial_debt` must be ≥ 0; negative values are rejected with HTTP 400.
- Existing customers without a set value default to `initial_debt = 0` (no behaviour change).

**FR-DBT-006 — Catat Pembayaran modal — payment method field**
- The "Catat Pembayaran" create-payment modal (used on both `/debt-payments` and `/debt-payments/:customerId`) must include a **Metode Pembayaran** selector with three options: **Tunai** (`cash`), **Transfer** (`transfer`), **QRIS** (`qris`). Default: Tunai.
- The selected method is sent to `POST /api/debt-payments` as the required `method` field.
- The Catatan field remains optional.

---

## 20. Cash Flow Page (FR-CSH)

**FR-CSH-001 — Page access and navigation**
- New page at route `/cash-flow`, accessible to **owner** role only.
- Accessible from the Lainnya hub ("Arus Kas" card with cash-flow SVG icon).
- Back button in page header navigates to `/lainnya`.
- Bottom nav active state: the "Lainnya" nav item remains active for `/cash-flow` (included in `SETTINGS_SUB_PATHS`).

**FR-CSH-002 — Date filter**
- Date input (`<input type="date">`) + conditional "Hari Ini" shortcut button.
- Default date = today WIB (`Intl.DateTimeFormat('sv-SE', { timeZone: 'Asia/Jakarta' })`).
- Selecting a new date immediately re-fetches all data for that date.

**FR-CSH-003 — Summary cards**
Four summary cards displayed in a 2×2 grid:
| Card | Color | Value |
|---|---|---|
| Kas Masuk | Green | Sum of all `cash_in` entries |
| Kas Keluar | Red | Sum of all `cash_out` entries |
| Net Kas | Blue (positive) / Red (negative) | Kas Masuk − Kas Keluar |
| Piutang Baru | Amber | Sum of all `new_debt` entries |

The four cards are unchanged by FR-CSH-006: recorded operational expenses are `cash_out` entries, so they are already counted inside **Kas Keluar** and **Net Kas** — there is no separate expense card and no additional field on the cash-flow response.

**FR-CSH-004 — Entry list with three flow types**
Each entry in the list has a left-colored border indicating its flow type:

| Flow Type | Color | Category | Source |
|---|---|---|---|
| `cash_in` | Green | `sale_payment` | `paid_amount` portion of a completed transaction |
| `cash_in` | Green | `debt_payment` | Standalone `DebtPayment` record |
| `cash_out` | Red | `stock_purchase` | `StockMovement` with `purchase_cost > 0` (Receive / Vendor Exchange) |
| `new_debt` | Amber | `debt_created` | `debt_amount` portion of a transaction (`total_amount − paid_amount`) |
| `cash_out` | Red | `operational_expense` | Owner-recorded operational expense (FR-CSH-006) |

Each row shows: flow-type badge (expense rows show a red **"Pengeluaran"** badge instead of "Kas Keluar"), description (e.g. "Penjualan – Toko Sedap"), staff name · time, and amount with +/− prefix and matching color.
Entries are sorted newest first within the selected date.

New API endpoint: `GET /api/cash-flow?date=YYYY-MM-DD` — defaults to today WIB; response: `CashFlowSummary`.

**FR-CSH-005 — Monthly export to XLSX**
- A "Unduh Laporan Bulanan" section is displayed below the date filter on the Arus Kas page (owner only).
- Contains a month/year picker (`<input type="month">`) defaulting to the current month (max = current month) and an "Unduh .xlsx" button.
- On click: fetches all entries for the selected calendar month via `cashFlowService.getRange(firstDay, lastDay)`, then generates and downloads a `.xlsx` file client-side using SheetJS (`xlsx` v0.18+, Apache-2.0).
- File name format: `LaporanArusKas_YYYY-MM_diekspor_YYYYMMDD.xlsx`.
- The downloaded file contains two sheets:
  1. **Ringkasan Bulanan** — report title, export timestamp, aggregate summary block (4 rows), then a daily breakdown table (one row per calendar day, plus a Total row). Columns: Tanggal | Kas Masuk (Rp) | Kas Keluar (Rp) | Net Kas (Rp) | Piutang Baru (Rp). Days with no activity show zeros.
  2. **Detail Transaksi** — all individual entries sorted oldest first. Columns: No | Tanggal | Waktu | Jenis Arus | Kategori | Keterangan | Dicatat Oleh | Jumlah (Rp). Amounts stored as plain numbers for native Excel summation.
- While the export is in progress, the button shows a spinner and "Memproses…" text and is disabled.
- On error, a toast notification is shown.
- The month picker is independent of the day-level date filter — they do not affect each other.
- Operational expenses (FR-CSH-006) are included: they count toward Kas Keluar in **Ringkasan Bulanan** and appear with category **Pengeluaran** in **Detail Transaksi**.

**FR-CSH-006 — Pengeluaran Operasional (Catat / Ubah / Hapus)**
Owner dapat mencatat pengeluaran operasional dengan deskripsi bebas — mis. bensin, iuran, listrik, tutup galon, keperluan kebersihan, gaji karyawan — langsung dari halaman Arus Kas. Setiap pengeluaran tampil sebagai entri `cash_out` dan ikut menambah kartu **Kas Keluar** serta laporan XLSX bulanan.

*Kategori (allow-list):* `fuel` (Bensin), `dues` (Iuran), `electricity` (Listrik), `gallon_cap` (Tutup Galon), `cleaning` (Kebersihan), `salary` (Gaji Karyawan), `other` (Lainnya).

*Field formulir:*
- **Kategori** (wajib) — dropdown berisi tujuh kategori di atas; default `fuel`
- **Deskripsi** (wajib, maks 255 karakter) — teks bebas, mis. "Isi bensin truk Andi"
- **Jumlah (Rp)** (wajib, > 0)
- **Tanggal** (wajib) — tanggal bisnis (WIB); default = tanggal filter halaman yang sedang aktif; tidak boleh di masa depan (input `max` = hari ini WIB)

*Perilaku:*
- Tombol **"+ Catat Pengeluaran"** berada di header halaman (owner only) dan membuka modal catat/ubah.
- Baris pengeluaran pada daftar arus kas memakai badge merah **"Pengeluaran"** dan menampilkan dua aksi ikon: **Ubah** (membuka modal terisi nilai saat ini) dan **Hapus** (dialog konfirmasi `"Hapus Pengeluaran"` yang menyebut deskripsi + jumlah).
- Deskripsi entri yang dihasilkan backend: `"{Label Kategori} - {Deskripsi}"` (mis. `"Bensin - Isi bensin truk Andi"`).
- Entri difilter berdasarkan **tanggal bisnis** (`expense_date`), bukan `created_at`, sehingga pengeluaran yang dicatat mundur tetap muncul pada hari yang benar. Timestamp entri memakai tanggal bisnis tersebut dengan jam pencatatan (WIB) agar pengurutan, pengelompokan harian, dan ekspor tetap konsisten.
- Setelah menyimpan pengeluaran dengan tanggal berbeda dari filter aktif, filter tanggal halaman otomatis berpindah ke tanggal tersebut agar baris baru langsung terlihat.
- Pengeluaran tidak mengubah jumlah kartu ringkasan (tetap 4 kartu) dan tidak menambah field pada `CashFlowSummary`.
- Akses: halaman Arus Kas tetap **owner only**. Sejak FR-STL-014, kurir dan kasir dapat mencatat, mengubah, dan menghapus pengeluaran **miliknya sendiri** dari halaman Tutup Kas (`/settlement`) dengan kategori dan tanggal terbatas; owner dapat mengubah atau menghapus pengeluaran siapa pun dari Arus Kas.

*Perbedaan tanggal dengan sumber lain:* seluruh sumber arus kas lain (transaksi, pembayaran hutang, pembelian stok) difilter dengan `created_at`, sedangkan pengeluaran difilter dengan `expense_date`. Bila `start_date` + `end_date` dikirim, pengeluaran disaring dengan `expense_date BETWEEN start_date AND end_date`.

*Endpoint (semua peran; kurir/kasir dibatasi sesuai FR-STL-014):*
- `GET /api/expenses?date=YYYY-MM-DD&user_id=` — daftar pengeluaran pada tanggal bisnis tersebut (default: hari ini WIB). Kurir/kasir hanya menerima pengeluarannya sendiri; `user_id` hanya berlaku untuk owner
- `POST /api/expenses` — body: `{ category, description, amount, expense_date }`
- `PUT /api/expenses/{id}` — body sama dengan `POST`; `404` bila id tidak ditemukan
- `DELETE /api/expenses/{id}` — mengembalikan `204 No Content`; `404` bila id tidak ditemukan

*Tabel:* `Expenses` — `id` (UUID PK), `category` (string), `description` (VARCHAR(255)), `amount` (DECIMAL(15,2)), `expense_date` (DATE), `created_by` (FK → Users), `created_at` (TIMESTAMPTZ). Migrasi EF: `AddExpensesTable`.

**Validasi FR-CSH-006**

| ID | Field | Rule | Error Message |
|---|---|---|---|
| VAL-CSH-001 | `category` | Wajib; harus salah satu dari `fuel`, `dues`, `electricity`, `gallon_cap`, `cleaning`, `salary`, `other` | `"Kategori pengeluaran wajib dipilih."` / `"Kategori pengeluaran tidak valid."` |
| VAL-CSH-002 | `description` | Wajib, maks 255 karakter | `"Deskripsi pengeluaran wajib diisi."` / `"Deskripsi pengeluaran tidak boleh lebih dari 255 karakter."` |
| VAL-CSH-003 | `amount` | Wajib, positif | `"Jumlah pengeluaran harus berupa angka positif."` |
| VAL-CSH-004 | `expense_date` | Wajib; tidak boleh di masa depan (WIB) | `"Tanggal pengeluaran wajib diisi."` / `"Tanggal pengeluaran tidak boleh di masa depan."` |

*Notifikasi Toast:* Catat → `"Pengeluaran berhasil dicatat."` · Ubah → `"Pengeluaran berhasil diperbarui."` · Hapus → `"Pengeluaran berhasil dihapus."` · Gagal → `"Terjadi kesalahan. Silakan coba lagi."`

---

## 21. Daily Settlement — Tutup Kas (FR-STL)

Settlement berjalan seperti closing batch pada mesin EDC: setiap kurir/kasir wajib menutup setiap hari kerja yang
memiliki aktivitas sebelum boleh mencatat pekerjaan baru di hari berikutnya, dan owner wajib menyetujuinya.
Hari kerja = tanggal kalender WIB (batas tengah malam, tanpa jam cut-off pada Fase 1).

### 21.1 Functional Requirements

**FR-STL-001 — Baris harian dibuat malas (lazy)**
Baris `DailySettlements` berstatus `open` dibuat saat pengguna pertama kali menulis apa pun pada tanggal tersebut
(transaksi, pembayaran, penugasan, pergerakan stok, pembayaran hutang, pengeluaran). Hari tanpa aktivitas tidak
pernah memiliki baris sehingga tidak pernah memblokir siapa pun, dan riwayat lama tidak perlu dimigrasi.

**FR-STL-002 — Dua gerbang**
- **Gerbang A (ketertundaan):** kurir/kasir yang memiliki baris berstatus `open`/`submitted`/`rejected` dengan
  `business_date < hari ini` tidak dapat membuat transaksi baru, penugasan baru, atau pergerakan stok —
  termasuk penerimaan/peminjaman kontainer manual (FR-CON-006) dan pengembalian kontainer kosong (FR-CON-008).
  Owner tidak terkena gerbang ini.
- **Gerbang B (imutabilitas):** setelah sebuah hari `approved`, seluruh data pada tanggal tersebut terkunci
  (tidak bisa dibuat, diubah, dibatalkan, dibayar, atau dibalik). Hanya `reopen` oleh owner (wajib alasan) yang
  dapat membukanya kembali.

**FR-STL-003 — Tanggal kerja** adalah tanggal kalender WIB dari `created_at` (transaksi, hutang, pengeluaran
memakai `expense_date`) dan `paid_at` pada pembayaran.

**FR-STL-004 — Angka settlement dihitung dari ledger**
Kas dihitung dari tabel `Payments` (bukan kolom cache `transactions.paid_amount`) sehingga pembayaran yang
diterima hari ini atas transaksi lama masuk ke settlement hari ini, bukan menulis ulang hari lama.
Ringkasan menampilkan: kas masuk tunai, kas keluar, penyesuaian selisih kas, kas yang seharusnya ada,
Transfer, QRIS, piutang baru, dan pembayaran hutang diterima.

**FR-STL-005 — Selisih kas wajib nol**
Pengajuan ditolak bila `counted_cash != expected_cash`. Pengguna harus memperbaiki transaksinya, atau meminta
owner mencatat Selisih Kas (FR-STL-009). Selisih stok/kontainer dicatat dan ditampilkan, tetapi tidak
memblokir pengajuan — owner yang memutuskan lewat setujui/tolak.

**FR-STL-006 — Rekonsiliasi stok & kontainer**
Untuk kendaraan yang ditugaskan ke pengguna, settlement menampilkan saldo terisi/kosong sistem per produk
(aturan sama dengan `GET /api/stock/levels`) beserta jumlah kontainer keluar dan kembali pada hari itu.

**FR-STL-007 — Atribusi pembayaran**
`Payments.created_by` menyimpan siapa yang menerima uang, sehingga kas masuk ke settlement penerima.
Baris lama tanpa `created_by` dianggap milik `transactions.staff_id`.

**FR-STL-008 — Perbaikan transaksi sebelum settlement**
Pembuat transaksi dapat mengubah transaksinya (item, jumlah, harga, jumlah bayar, metode, referensi, catatan)
selama hari tersebut belum `approved`. Alasan wajib diisi dan setiap perubahan dicatat pada `AuditLogs`
(old → new). Perubahan item menulis ulang pergerakan dispatch (dibalik lalu dibuat ulang) dan pinjaman
kontainer. Mengubah pelanggan dan membatalkan transaksi tidak termasuk.

**FR-STL-009 — Selisih Kas (owner)**
Owner dapat mencatat koreksi kas bertanda untuk seorang pengguna pada tanggal tertentu
(`cash_adjustment`, negatif = kas kurang, positif = kas lebih). Catatan muncul di Arus Kas sebagai
`cash_in`/`cash_out` kategori `cash_variance` dan menambah/mengurangi kas yang seharusnya ada.

**FR-STL-010 — Tanggal mulai berlaku**
`Settlement:EnforcementStartDate` pada konfigurasi menentukan tanggal kerja paling awal yang ditegakkan,
sehingga mengaktifkan fitur ini tidak memblokir pengguna karena riwayat lamanya.

**FR-STL-011 — Owner juga menutup harinya**
Owner tidak diblokir, tetapi tetap memiliki baris settlement dan dapat mengajukan serta menyetujui harinya
sendiri (hanya ada satu owner pada Fase 1).

**FR-STL-012 — Titik masuk per peran**
Halaman `/settlement` terbuka untuk semua peran, tetapi titik masuknya berbeda karena `/lainnya` hanya dapat
diakses owner:
- **Kurir dan Kasir:** tombol **Tutup Kas** pada header halaman Transaksi (bersebelahan dengan "+ Transaksi Baru"),
  selalu tampil dan tidak bergantung pada status pemblokiran. Tombol ini sengaja **tidak** dirender untuk owner.
- **Owner:** kartu **Tutup Kas** pada halaman Lainnya (`/lainnya`), mengikuti pola hub yang sudah ada.
- **Semua peran, termasuk owner:** saat terkena Gerbang A, banner di halaman Transaksi dan Stok menyediakan
  tombol **Buka Tutup Kas**.

Navigasi bawah tidak berubah: kurir dan kasir tetap memakai item **Profil**, bukan **Lainnya**.

**FR-STL-013 — Tampilan detail untuk owner**
Owner dapat membuka detail sebuah settlement dari tombol **Detail** pada barisnya. Detail diambil dari
`GET /api/settlements/{id}` dan menampilkan:
- header: nama pengguna, tanggal kerja, status, waktu pengajuan, serta waktu dan nama peninjau;
- tabel rincian per metode pembayaran (Tunai, Transfer, QRIS) berisi nilai sistem, nilai fisik, dan selisih;
- ringkasan kas yang seharusnya ada, kas fisik dihitung, piutang baru, dan pembayaran hutang diterima;
- tabel rekonsiliasi stok kendaraan yang dapat digeser ke samping pada layar sempit;
- jejak audit aksi-aksi pada settlement tersebut (diajukan, disetujui, ditolak, dibuka kembali, selisih kas)
  beserta alasan, pelaku, dan waktunya; serta
- catatan pengguna dan catatan peninjauan bila ada.

Aksi **Setujui** tersedia di dalam modal; **Tolak**, **Buka Kembali**, dan **Selisih Kas** menutup modal detail
lalu membuka modal alasan yang sudah ada (modal tidak bertingkat). Setelah aksi berhasil, modal detail memuat ulang
datanya sehingga snapshot dan jejak audit terbaru langsung terlihat. Hanya owner yang melihat tombol **Detail**;
pengguna biasa hanya melihat riwayatnya sendiri tanpa aksi peninjauan. Sejak FR-STL-014, modal detail juga
menampilkan daftar pengeluaran pengguna pada tanggal tersebut (kategori, deskripsi, jumlah, beserta totalnya).

**FR-STL-014 — Pengeluaran kurir/kasir pada Tutup Kas**
Kurir dan kasir dapat mencatat pengeluaran operasional yang mereka bayar sendiri dari kas yang dibawa (mis. bensin
di jalan, tutup galon, keperluan kebersihan) langsung dari halaman `/settlement`, memakai tabel dan endpoint
`/api/expenses` yang sama dengan FR-CSH-006. Pengeluaran tersebut mengurangi **Kas yang seharusnya ada** pada
settlement hari itu (FR-STL-004) dan otomatis tampil di Arus Kas owner sebagai entri `cash_out` kategori
`operational_expense` dengan nama pencatatnya.

*Tampilan (hanya kurir dan kasir; owner tetap mencatat pengeluaran dari Arus Kas):*
- Blok **Pengeluaran** di dalam kartu ringkasan, di bawah daftar angka ringkasan, berisi daftar pengeluaran pengguna
  pada tanggal ringkasan (label kategori, deskripsi, jumlah) beserta totalnya, atau teks `"Belum ada pengeluaran."`.
- Tombol **"+ Catat Pengeluaran"** membuka modal untuk **satu** pengeluaran (Kategori, Deskripsi, Jumlah). Bila ada
  lebih dari satu pengeluaran, modal dibuka lagi untuk masing-masing; tidak ada input massal. Tanggal tidak dapat
  dipilih: selalu tanggal ringkasan yang sedang tampil, dan ditampilkan sebagai keterangan di dalam modal.
- Setiap baris memiliki aksi ikon **Ubah** (modal yang sama, terisi nilai saat ini) dan **Hapus** (dialog konfirmasi
  `"Hapus Pengeluaran"` yang menyebut deskripsi + jumlah) selama hari tersebut belum `approved`. Setelah disetujui,
  daftar hanya dapat dibaca dan tombol tambah disembunyikan.
- Tombol tambah dinonaktifkan selama pengguna terkena Gerbang A; ubah dan hapus tetap tersedia.
- Setelah setiap simpan, ubah, atau hapus, ringkasan dimuat ulang dan isian **Kas fisik yang dihitung** di-reset ke
  kas yang seharusnya ada yang baru.

*Aturan (ditegakkan di service, bukan hanya di UI):*
- **Kategori terbatas:** kurir/kasir hanya dapat memakai `fuel` (Bensin), `gallon_cap` (Tutup Galon), `cleaning`
  (Kebersihan), dan `other` (Lainnya). `dues`, `electricity`, dan `salary` tetap khusus owner.
- **Milik sendiri:** kurir/kasir hanya melihat, mengubah, dan menghapus pengeluaran yang mereka catat sendiri.
- **Tanggal:** kurir/kasir hanya dapat mencatat pengeluaran untuk **hari ini** (tunduk pada Gerbang A), atau untuk
  hari kerja sebelumnya miliknya yang sudah memiliki baris settlement dan belum `approved` (jalur perbaikan, tidak
  terkena Gerbang A). Mencatat mundur ke tanggal tanpa baris settlement ditolak agar tidak membuat hari tertunda
  baru. Mengubah pengeluaran tanpa memindahkan tanggalnya juga tidak terkena Gerbang A.
- **Gerbang B** berlaku seperti biasa: pengeluaran pada hari `approved` tidak dapat dibuat, diubah, atau dihapus.
- Hari berstatus `submitted` tetap dapat diubah. Kas yang seharusnya ada ikut berubah, sehingga pengguna perlu
  mengajukan ulang.
- Perilaku owner tidak berubah: semua kategori, tanggal mana pun yang belum `approved`, serta ubah/hapus pengeluaran
  siapa pun dari Arus Kas.

### 21.2 Matriks Izin

| Aksi | Owner | Kurir | Kasir |
|---|---|---|---|
| Lihat settlement sendiri | ✅ | ✅ | ✅ |
| Lihat settlement semua pengguna | ✅ | ❌ | ❌ |
| Ajukan / tutup kas | ✅ | ✅ | ✅ |
| Setujui / tolak / buka kembali | ✅ | ❌ | ❌ |
| Catat Selisih Kas | ✅ | ❌ | ❌ |
| Tambah pembayaran pada transaksi sendiri | ✅ | ✅ | ✅ |
| Catat / ubah / hapus pengeluaran sendiri (FR-STL-014) | ✅ (Arus Kas) | ✅ | ✅ |

### 21.3 Validasi

| ID | Field | Rule | Pesan |
|---|---|---|---|
| VAL-STL-001 | `counted_cash` | Wajib; `counted_cash - expected_cash` harus 0 | `"Kas fisik ... tidak sama dengan perhitungan sistem ..."` (kode `CASH_VARIANCE`) |
| VAL-STL-002 | `business_date` | Tidak boleh di masa depan (WIB) | `"Tanggal settlement tidak boleh di masa depan."` |
| VAL-STL-003 | `business_date` | Harus memiliki aktivitas | `"Tidak ada aktivitas pada tanggal tersebut, jadi tidak perlu settlement."` (kode `NO_ACTIVITY`) |
| VAL-STL-004 | `reason` (edit transaksi, tolak, buka kembali, selisih kas) | Wajib | `"Alasan perubahan wajib diisi."` / `"Alasan penolakan wajib diisi."` / `"Alasan membuka kembali wajib diisi."` / `"Alasan selisih kas wajib diisi."` |
| VAL-STL-005 | `amount` (Selisih Kas) | Wajib, tidak boleh 0 | `"Jumlah selisih kas tidak boleh nol."` |
| VAL-STL-006 | Tambah pembayaran | Kurir/kasir hanya untuk transaksinya sendiri | `"Anda hanya dapat mencatat pembayaran untuk transaksi Anda sendiri."` |
| VAL-STL-007 | Edit transaksi | Hanya transaksi sendiri (kecuali owner); tidak untuk hari `approved` | `"Anda hanya dapat mengubah transaksi Anda sendiri."` |
| VAL-STL-008 | Ubah / hapus pengeluaran | Kurir/kasir hanya untuk pengeluarannya sendiri | `"Anda hanya dapat mengubah atau menghapus pengeluaran Anda sendiri."` |
| VAL-STL-009 | `category` (pengeluaran kurir/kasir) | Hanya `fuel`, `gallon_cap`, `cleaning`, `other` | `"Kategori pengeluaran ini hanya dapat dicatat oleh owner."` |
| VAL-STL-010 | `expense_date` (pengeluaran kurir/kasir) | Hari ini, atau hari kerja sebelumnya yang memiliki settlement belum `approved` | `"Pengeluaran hanya dapat dicatat untuk hari ini atau hari kerja yang settlement-nya belum disetujui."` |

### 21.4 Notifikasi

Tutup kas → `"Settlement berhasil diajukan. Menunggu persetujuan owner."` · Setujui → `"Settlement disetujui."` ·
Tolak → `"Settlement ditolak. Pengguna harus memperbaiki lalu mengajukan ulang."` · Buka kembali →
`"Settlement dibuka kembali."` · Selisih kas → `"Selisih kas berhasil dicatat."`
