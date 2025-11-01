using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Controllers
{
    public class ReservationsController : Controller
    {
        private readonly LibraryDbContext _context;

        public ReservationsController(LibraryDbContext context)
        {
            _context = context;
        }

        // GET: Reservations/Create
        public async Task<IActionResult> Create(int bookId)
        {
            var book = await _context.Books.FindAsync(bookId);
            if (book == null)
            {
                return NotFound();
            }

            ViewBag.BookTitle = book.Title;

            // --- LOGIC ใหม่: แยกผู้ยืมปัจจุบันออกจากคิวจอง ---
            // 1. ค้นหา "ผู้ยืมปัจจุบัน" (คนที่ยืมอยู่และยังไม่คืน)
            ViewBag.CurrentBorrower = await _context.Loans
                                                .Include(l => l.Member)
                                                .FirstOrDefaultAsync(l => l.BookId == bookId && l.ReturnDate == null);

            // 2. ค้นหา "คิวรอ" (คนที่จองไว้)
            ViewBag.ReservationQueue = await _context.Reservations
                                                .Include(r => r.Member)
                                                .Where(r => r.BookId == bookId)
                                                .OrderBy(r => r.ReservationDate)
                                                .ToListAsync();
            // --- จบ LOGIC ใหม่ ---

            // 3. เตรียมข้อมูลสำหรับฟอร์มการจองใหม่
            var reservation = new Reservation { BookId = bookId };
            ViewBag.MemberList = new SelectList(_context.Members, "MemberId", "FirstName");

            return View(reservation);
        }

        // POST: Reservations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("BookId,MemberId")] Reservation reservation)
        {
            if (ModelState.IsValid)
            {
                var book = await _context.Books.FindAsync(reservation.BookId);
                if (book == null)
                {
                    return NotFound();
                }

                // --- LOGIC ใหม่: ตรวจสอบว่ามีคนยืมอยู่แล้วหรือไม่ ---
                var hasActiveLoan = await _context.Loans.AnyAsync(l => l.BookId == book.BookId && l.ReturnDate == null);

                if (!hasActiveLoan) // ถ้าหนังสือว่าง: สร้างการยืมใหม่ทันที
                {
                    var newLoan = new Loan
                    {
                        BookId = book.BookId,
                        MemberId = reservation.MemberId.Value, // .Value เพื่อดึงค่า int ออกมา
                        LoanDate = DateOnly.FromDateTime(DateTime.Today),
                        DueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1)) // กำหนดวันคืน 14 วัน
                    };
                    _context.Loans.Add(newLoan);

                    // อัปเดตสถานะหนังสือเป็น On Loan
                    book.Status = "On Loan";
                }
                else // ถ้าหนังสือไม่ว่าง: ให้เพิ่มเข้าคิวจองตามปกติ
                {
                    reservation.ReservationDate = DateOnly.FromDateTime(DateTime.Today);
                    _context.Reservations.Add(reservation);
                }
                // --- จบ LOGIC ใหม่ ---

                await _context.SaveChangesAsync();
                // กลับไปที่หน้าคิวของหนังสือเล่มเดิมเพื่อดูผลลัพธ์
                return RedirectToAction("Create", new { bookId = reservation.BookId });
            }

            // ถ้ากรอกข้อมูลไม่ครบ ให้เตรียมข้อมูลแล้วกลับไปหน้าฟอร์มเดิม
            ViewBag.BookTitle = _context.Books.Find(reservation.BookId)?.Title;
            ViewBag.CurrentBorrower = await _context.Loans.Include(l => l.Member).FirstOrDefaultAsync(l => l.BookId == reservation.BookId && l.ReturnDate == null);
            ViewBag.ReservationQueue = new List<Reservation>(); // สร้าง List ว่างไว้กัน Error
            ViewBag.MemberList = new SelectList(_context.Members, "MemberId", "FirstName", reservation.MemberId);
            return View(reservation);
        }

        // POST: Reservations/Delete/5 --- ***แก้ไขส่วนนี้***
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation != null)
            {
                int bookId = reservation.BookId.Value; // เก็บ BookId ไว้ก่อนจะลบ
                _context.Reservations.Remove(reservation);
                await _context.SaveChangesAsync();

                // --- LOGIC ใหม่: ตรวจสอบและอัปเดตสถานะหนังสือ ---
                var hasOtherReservations = await _context.Reservations.AnyAsync(r => r.BookId == bookId);
                var hasActiveLoan = await _context.Loans.AnyAsync(l => l.BookId == bookId && l.ReturnDate == null);

                // ถ้าไม่มีคิวจองเหลือ และไม่มีคนยืมอยู่ ให้เปลี่ยนสถานะกลับเป็น Available
                if (!hasOtherReservations && !hasActiveLoan)
                {
                    var book = await _context.Books.FindAsync(bookId);
                    if (book != null)
                    {
                        book.Status = "Available";
                        await _context.SaveChangesAsync();
                    }
                }
                // --- จบ LOGIC ใหม่ ---

                // กลับไปที่หน้าคิวของหนังสือเล่มเดิม
                return RedirectToAction("Create", new { bookId = bookId });
            }
            return RedirectToAction("Index", "Books"); // ถ้าหาไม่เจอ ให้กลับไปหน้าหลัก
        }

        // ... (เมธอดอื่นๆ ที่เหลือปล่อยไว้เหมือนเดิม) ...
        private bool ReservationExists(int id)
        {
            return _context.Reservations.Any(e => e.ReservationId == id);
        }
    }
}