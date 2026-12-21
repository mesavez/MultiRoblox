# MultiRoblox

[English](#english) | [ไทย](#ไทย)

## English

A Windows app for running several Roblox windows at the same time. The interface is in English or Thai.

### What version 0.0.2 does

- Lets you open more than one Roblox window, by holding the `ROBLOX_singletonMutex` and `ROBLOX_singletonEvent` mutexes
- If Roblox is already running, asks before closing all of it
- Shows a card for each window: avatar, display name, username, PID, start time and RAM
- Works out which account each window uses from the Roblox logs (known once it has joined a game)
- Switches to a window, or closes one after a confirmation
- A gear button opens Settings: theme, language and cookie lock. Point at a switch to read what it does
- English (default) or Thai
- Dark (default) or light theme
- Play time in minutes on each card, counted from when the window started
- Resizable and maximizable, with cards in up to four columns; with more cards than fit, scroll with the mouse wheel
- `Esc` leaves Settings
- Minimize to the taskbar, or hide to the hidden icons area with its own button; double-click the icon to open it again
- Hover, card and theme animations
- Cookie lock switch (off by default): keeps other programs out of `RobloxCookies.dat`, to try to stop windows switching accounts after a teleport. Not yet proven to work; while it is on, Roblox or Studio may not remember a new login.
- A card follows its window when the account changes
- A card shows when the game disconnected or kicked that window, and the tray icon notifies you
- The window opens where and how big you left it
- The version number is in the bottom corner, with a link when a newer release exists (only once the repository is public)
- Nicknames for accounts: the pencil next to a name
- Graphite and mint look with the Mitr font
- Close all button in the footer, with a confirmation
- Total RAM of the game windows in the footer; it turns red when the whole machine is above 85% memory use
- Rejoin button on a card whose game dropped it: starts the same place again in a new window. Roblox picks the account itself (the one currently signed in), so it may not be the account of that card
- The game name on each card, found from the place id in the log
- CPU % next to RAM on each card
- A notification when a window closes on its own (exit code other than 0); click it to rejoin
- Tile button in the footer: lays the game windows out in a grid on the screen the app is on (tested at 100% display scaling only)
- Compact mode: the list button in the header switches to one slim row per window
- Auto rejoin (off by default): when a game drops a window, starts the same place again after 10 seconds, at most 3 times per window in 10 minutes. Same account caveat as the Rejoin button. A kick for joining from another device is not retried.
- Background saver (off by default): windows you are not using run at below-normal priority so the one you play gets the CPU first; everything returns to normal when you turn it off or close the app

### Before you use it

- This is an unofficial tool. Running several clients or extra accounts may break Roblox's Terms or a game's rules, and an account could be moderated. Use it at your own risk.
- If Roblox is already open when the app starts, saying yes closes every window. Unsaved progress is lost.
- The Close button on a card ends that game at once.
- Keep the app open while you play. Closing it with the X button releases the unlock.
- Every extra window uses more memory, CPU and network.
- The `.exe` is not code-signed, so Windows may warn you. Download it only from this repository's Releases.

### Privacy

The app does not read cookies or passwords. It sends only the user id and the place id to Roblox's public API, to get the name, avatar and game name. The optional cookie lock holds Roblox's cookie file open without reading it. Your settings are saved in `%APPDATA%\MultiRoblox\settings.txt`. It also asks GitHub for the latest release number; nothing about you is sent.

### How to use

Windows 10 or 11.

1. Download `MultiRoblox.exe` from Releases, or run `build.cmd` (it uses the .NET Framework 4 compiler that comes with Windows)
2. Open `MultiRoblox.exe` and keep it open while you play
3. Open one Roblox window per account

### Known issues

- After a teleport that asks for a captcha, other windows may join as that same account and get kicked ("joined a game from another device"). The likely cause is that all windows share one `RobloxCookies.dat` file.

### License

[MIT with Commons Clause](LICENSE): you may use, modify and share it, but not sell it. This is not affiliated with or endorsed by Roblox Corporation.

### Font

Uses the Mitr font under the SIL Open Font License. See [fonts/OFL.txt](fonts/OFL.txt).

## ไทย

โปรแกรมบน Windows สำหรับเปิด Roblox หลายหน้าต่างพร้อมกัน หน้าตาเลือกได้ทั้งภาษาอังกฤษและไทย

### เวอร์ชัน 0.0.2 ทำอะไรได้

- ปลดล็อกให้เปิด Roblox ได้หลายหน้าต่าง โดยถือ mutex `ROBLOX_singletonMutex` และ `ROBLOX_singletonEvent` ไว้
- ถ้ามี Roblox เปิดอยู่ก่อนแล้ว จะถามก่อนปิดทั้งหมด
- แสดงการ์ดของแต่ละหน้าต่าง: รูปโปรไฟล์, ชื่อที่แสดง, ชื่อผู้ใช้, PID, เวลาเริ่ม และ RAM
- ดูว่าแต่ละหน้าต่างเป็นบัญชีไหนจาก log ของ Roblox (รู้หลังเข้าร่วมเกมแล้ว)
- สลับไปหน้าต่างที่ต้องการ หรือปิดทีละหน้าต่างโดยมีหน้ายืนยัน
- ปุ่มฟันเฟืองเปิดหน้าตั้งค่า: ธีม ภาษา และล็อก cookie ชี้เมาส์ที่สวิตช์เพื่ออ่านคำอธิบาย
- เลือกภาษาอังกฤษ (ค่าเริ่มต้น) หรือไทย
- ธีมมืด (ค่าเริ่มต้น) หรือสว่าง
- แสดงเวลาเล่นเป็นนาทีบนการ์ด นับจากตอนที่เปิดหน้าต่าง
- ย่อขยายและขยายเต็มจอได้ การ์ดเรียงได้สูงสุด 4 คอลัมน์ ถ้าการ์ดเกินหน้าจอให้เลื่อนด้วยล้อเมาส์
- กด `Esc` เพื่อออกจากหน้าตั้งค่า
- ย่อลง taskbar ได้ตามปกติ หรือกดปุ่มซ่อนเพื่อไปอยู่ใน hidden icons แล้วดับเบิลคลิกไอคอนเพื่อเปิดกลับ
- มี animation ตอนชี้เมาส์ ตอนการ์ดปรากฏ และตอนเปลี่ยนธีม
- สวิตช์ล็อก cookie (ปิดเป็นค่าเริ่มต้น): กันโปรแกรมอื่นเข้าถึง `RobloxCookies.dat` เพื่อลองแก้ปัญหาหน้าต่างสลับบัญชีหลัง teleport ยังไม่ได้พิสูจน์ว่าได้ผล และระหว่างเปิดอยู่ Roblox หรือ Studio อาจจำการล็อกอินใหม่ไม่ได้
- การ์ดอัปเดตตามเมื่อหน้าต่างเปลี่ยนบัญชี
- การ์ดบอกเมื่อหน้าต่างหลุดหรือถูกเตะออกจากเกม และไอคอนจะแจ้งเตือน
- จำตำแหน่งและขนาดหน้าต่างครั้งล่าสุด
- แสดงเลขเวอร์ชันที่มุมล่าง และมีลิงก์เมื่อมี release ใหม่ (ใช้ได้เมื่อ repo เป็น Public)
- ตั้งชื่อเล่นให้บัญชีได้ กดรูปดินสอข้างชื่อ
- หน้าตาโทนดำ เทา และ mint กับฟอนต์ Mitr
- ปุ่มปิดทั้งหมดที่ footer มีหน้ายืนยัน
- แสดง RAM รวมของหน้าต่างเกมที่ footer และเป็นสีแดงเมื่อทั้งเครื่องใช้หน่วยความจำเกิน 85%
- ปุ่มเข้าใหม่บนการ์ดที่เกมหลุด: เปิดแมพเดิมอีกครั้งในหน้าต่างใหม่ โดย Roblox จะเลือกบัญชีเอง (บัญชีที่ล็อกอินอยู่ตอนนี้) จึงอาจไม่ใช่บัญชีของการ์ดนั้น
- แสดงชื่อเกมบนการ์ด หาจาก place id ใน log
- แสดง CPU % ข้าง RAM บนการ์ด
- แจ้งเตือนเมื่อหน้าต่างปิดไปเอง (exit code ไม่ใช่ 0) กดที่แจ้งเตือนเพื่อเข้าเกมใหม่ได้
- ปุ่มจัดเรียงที่ footer: เรียงหน้าต่างเกมเป็นตารางบนจอที่โปรแกรมอยู่ (ทดสอบที่สเกลจอ 100% เท่านั้น)
- โหมดกะทัดรัด: ปุ่มรายการที่ header สลับเป็นแถวบางหนึ่งแถวต่อหน้าต่าง
- เข้าเกมใหม่อัตโนมัติ (ปิดเป็นค่าเริ่มต้น): เมื่อเกมตัดหน้าต่างหลุด จะเปิดแมพเดิมใหม่หลัง 10 วินาที สูงสุด 3 ครั้งต่อหน้าต่างใน 10 นาที มีข้อควรรู้เรื่องบัญชีเหมือนปุ่มเข้าใหม่ และถ้าถูกเตะเพราะเข้าเกมจากที่อื่นจะไม่เข้าใหม่
- ประหยัดทรัพยากรพื้นหลัง (ปิดเป็นค่าเริ่มต้น): หน้าต่างที่ไม่ได้ใช้จะทำงานด้วยลำดับความสำคัญต่ำกว่าปกติ เพื่อให้หน้าต่างที่เล่นอยู่ได้ CPU ก่อน และกลับเป็นปกติเมื่อปิดสวิตช์หรือปิดโปรแกรม

### ข้อควรระวัง

- โปรแกรมนี้ไม่ใช่ของทางการ การเปิดหลายหน้าต่างหรือใช้บัญชีสำรองอาจผิดข้อกำหนดของ Roblox หรือกฎของเกม และบัญชีอาจถูกลงโทษได้ ใช้โดยรับความเสี่ยงเอง
- ถ้ามี Roblox เปิดอยู่ตอนเปิดโปรแกรม แล้วกดตกลง ทุกหน้าต่างจะถูกปิด ความคืบหน้าที่ยังไม่บันทึกจะหาย
- ปุ่มปิดบนการ์ดจะปิดเกมนั้นทันที
- เปิดโปรแกรมค้างไว้ขณะเล่น การกดปุ่ม X จะเลิกปลดล็อก
- แต่ละหน้าต่างที่เพิ่มจะใช้ RAM, CPU และเน็ตมากขึ้น
- ไฟล์ `.exe` ไม่ได้ลงลายเซ็น Windows อาจขึ้นเตือน ดาวน์โหลดจากหน้า Releases ของ repo นี้เท่านั้น

### ความเป็นส่วนตัว

โปรแกรมไม่อ่าน cookie หรือรหัสผ่าน ส่งแค่ user id และ place id ไปที่ API สาธารณะของ Roblox เพื่อขอชื่อ รูปโปรไฟล์ และชื่อเกม ส่วนสวิตช์ล็อก cookie แค่เปิดไฟล์ cookie ของ Roblox ค้างไว้โดยไม่อ่าน ค่าที่ตั้งไว้ถูกเก็บที่ `%APPDATA%\MultiRoblox\settings.txt` และถาม GitHub เรื่องเลขเวอร์ชันล่าสุดโดยไม่ส่งข้อมูลของคุณ

### วิธีใช้

ใช้ได้บน Windows 10 หรือ 11

1. ดาวน์โหลด `MultiRoblox.exe` จากหน้า Releases หรือรัน `build.cmd` (ใช้คอมไพเลอร์ของ .NET Framework 4 ที่มากับ Windows)
2. เปิด `MultiRoblox.exe` แล้วเปิดค้างไว้ตลอดเวลาที่เล่น
3. เปิด Roblox ตามจำนวนบัญชีที่ต้องการ

### ปัญหาที่ยังมี

- หลัง teleport ที่ต้องยืนยัน captcha หน้าต่างอื่นอาจเข้าเกมเป็นบัญชีเดียวกันแล้วถูกเตะ ("joined a game from another device") สาเหตุที่น่าจะเป็นคือทุกหน้าต่างใช้ไฟล์ `RobloxCookies.dat` ร่วมกัน

### License

[MIT + Commons Clause](LICENSE): ใช้ แก้ และแจกต่อได้ แต่ห้ามขาย โปรแกรมนี้ไม่เกี่ยวข้องกับและไม่ได้รับการรับรองจาก Roblox Corporation

### ฟอนต์

ใช้ฟอนต์ Mitr ภายใต้ SIL Open Font License ดู [fonts/OFL.txt](fonts/OFL.txt)
