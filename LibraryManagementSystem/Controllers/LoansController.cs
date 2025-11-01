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
    public class LoansController : Controller
    {
        private readonly LibraryDbContext _context;

        public LoansController(LibraryDbContext context)
        {
            _context = context;
        }

        // GET: Loans
        public async Task<IActionResult> Index()
        {
            var loansToReturn = await _context.Loans
                .Include(l => l.Book)
                .Include(l => l.Member)
                .Where(l => l.ReturnDate == null)
                .OrderByDescending(l => l.LoanDate)
                .ToListAsync();

            return View(loansToReturn);
        }

        // GET: Loans/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var loan = await _context.Loans.FindAsync(id);
            if (loan == null)
            {
                return NotFound();
            }
            return View(loan);
        }

        // POST: Loans/Edit/5 --- ***แก้ไขส่วนนี้***
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("LoanId,DueDate")] Loan loanFromForm)
        {
            if (id != loanFromForm.LoanId)
            {
                return NotFound();
            }

            // 1. ดึงข้อมูลการยืมฉบับเต็มจากฐานข้อมูลมาก่อน
            var loanToUpdate = await _context.Loans.FindAsync(id);

            if (loanToUpdate == null)
            {
                return NotFound();
            }

            // 2. ตรวจสอบ ModelState
            if (ModelState.IsValid)
            {
                try
                {
                    // 3. อัปเดตเฉพาะ DueDate ที่ได้รับมาจากฟอร์ม
                    loanToUpdate.DueDate = loanFromForm.DueDate;
                    _context.Update(loanToUpdate);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LoanExists(loanToUpdate.LoanId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(loanToUpdate); // ส่งข้อมูลฉบับเต็มกลับไปที่ View หากเกิด Error
        }


        // POST: Loans/ReturnBook/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnBook(int id)
        {
            var loan = await _context.Loans.FindAsync(id);
            if (loan == null) return NotFound();

            loan.ReturnDate = DateOnly.FromDateTime(DateTime.Today);

            var book = await _context.Books.FindAsync(loan.BookId);
            if (book == null) return NotFound();

            if (loan.ReturnDate > loan.DueDate)
            {
                var daysOverdue = loan.ReturnDate.Value.DayNumber - loan.DueDate.DayNumber;
                var fineRate = 5;
                var fineAmount = daysOverdue * fineRate;
                var newFine = new Fine { LoanId = loan.LoanId, FineAmount = fineAmount };
                _context.Fines.Add(newFine);
            }

            var firstInQueue = await _context.Reservations
                                        .Where(r => r.BookId == book.BookId)
                                        .OrderBy(r => r.ReservationDate)
                                        .FirstOrDefaultAsync();

            if (firstInQueue != null)
            {
                var newLoan = new Loan
                {
                    BookId = book.BookId,
                    MemberId = firstInQueue.MemberId,
                    LoanDate = DateOnly.FromDateTime(DateTime.Today),
                    DueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
                };
                _context.Loans.Add(newLoan);
                _context.Reservations.Remove(firstInQueue);
                book.Status = "On Loan";
            }
            else
            {
                book.Status = "Available";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool LoanExists(int id)
        {
            return _context.Loans.Any(e => e.LoanId == id);
        }
    }
}