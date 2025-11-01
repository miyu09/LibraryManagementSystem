using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models;

public partial class Reservation
{
    public int ReservationId { get; set; }

    public int? BookId { get; set; }

    // --- ส่วนที่แก้ไข ---
    [Required(ErrorMessage = "กรุณาเลือกสมาชิกผู้จอง")]
    public int? MemberId { get; set; }
    // --- จบส่วนที่แก้ไข ---

    public DateOnly ReservationDate { get; set; }

    public virtual Book? Book { get; set; }

    public virtual Member? Member { get; set; }
}