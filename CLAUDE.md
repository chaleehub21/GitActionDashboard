# Development Workflow

โปรเจคนี้บังคับใช้ workflow แบบ 3 ขั้นตอนทุกครั้งที่จะเพิ่ม feature ใหม่:

**Architecture → Specs → Tickets**

เอกสารทั้งหมดอยู่ที่ `document/`:
- `document/architecture/` — ภาพรวม structure, technology stack ของโปรเจค
- `document/specs/` — รายละเอียดการ implement ของแต่ละ feature
- `document/ticket/1.todo/`, `2.doing/`, `3.done/` — งานย่อยที่แตกจาก specs

## ขั้นตอนเมื่อมี feature ใหม่

1. **เช็คก่อนว่า feature นี้กระทบ architecture หรือไม่**
   (เพิ่มเทคโนโลยี/library ใหม่, เปลี่ยน folder structure, เพิ่ม service/module ใหม่ ฯลฯ)

2. **ถ้ากระทบ architecture:**
   - เขียน/อัปเดตเอกสารใน `document/architecture/` ก่อน อธิบายว่าเพิ่มอะไร ทำไม กระทบ structure ตรงไหน
   - **หยุดรอ user review และ confirm** ก่อนไปขั้นตอนถัดไป ห้ามข้ามเอง

3. **เขียน Specs** (`document/specs/`)
   - อธิบายว่า feature นี้จะ implement อย่างไร ทำอะไรบ้าง อ้างอิง architecture ที่ confirm แล้ว (ถ้ามี)
   - **หยุดรอ user review และ confirm** ก่อนไปขั้นตอนถัดไป ห้ามข้ามเอง

4. **แตก Tickets** (`document/ticket/`)
   - แตก specs ที่ confirm แล้วเป็น ticket ย่อย ๆ วางไว้ใน `1.todo/`
   - เมื่อเริ่มทำ ticket ใดให้ย้ายไฟล์นั้นไป `2.doing/`
   - เมื่อทำเสร็จและ verify แล้วให้ย้ายไป `3.done/`
   - หยิบ ticket ถัดไปจาก `1.todo/` มาทำต่อไปเรื่อย ๆ จนกว่า `1.todo/` จะว่าง (ทำทีละ ticket ไม่ทำพร้อมกันหลายใบ เว้นแต่ user สั่งให้ทำขนาน)

## กรณี feature ไม่กระทบ architecture

ข้ามขั้นตอน Architecture ไปเลย ทำแค่ **Specs → Tickets**

## กฎสำคัญ

- ห้ามเริ่มเขียนโค้ด production ก่อนที่ specs และ tickets ที่เกี่ยวข้องจะถูกสร้างและ user confirm แล้ว เว้นแต่ user สั่งให้ทำทันที
- ห้ามข้ามขั้นตอนการ review ของ user ระหว่าง Architecture และ Specs
- ticket 1 ใบ = 1 ไฟล์ markdown ย้ายไปมาระหว่างโฟลเดอร์ตามสถานะ (todo/doing/done) ไม่ต้องมี field สถานะซ้ำในไฟล์

## Naming Convention

ไฟล์ทุกประเภทต้องมี prefix ตามรูปแบบด้านล่าง โดยเลขรันต่อเนื่องแยกตามประเภท (architecture, specs, ticket มีเลขรันของตัวเอง ไม่ผูกกัน) เริ่มที่ 001 และ pad เป็น 3 หลัก:

- Architecture: `architecture-{NNN}-{slug}.md` เช่น `architecture-001-add-signalr.md`
- Specs: `specs-{NNN}-{slug}.md` เช่น `specs-001-add-auth.md`
- Ticket: `ticket-{NNN}-{slug}.md` เช่น `ticket-001-add-auth.md`

`{slug}` คือชื่อ feature แบบสั้น ๆ เป็น kebab-case ให้สื่อความหมาย ticket ที่แตกมาจาก specs เดียวกันสามารถใช้ slug เดียวกันได้ แต่เลข `{NNN}` ของ ticket จะรันของตัวเอง (ไม่ใช่เลขเดียวกับ specs) ก่อนตั้งชื่อไฟล์ใหม่ ให้เช็คเลขล่าสุดในโฟลเดอร์นั้นก่อนเสมอเพื่อไม่ให้ชนกัน
