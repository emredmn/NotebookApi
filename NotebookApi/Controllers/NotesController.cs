using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NotebookApi.Data;
using NotebookApi.Models;
using System.Security.Claims;

namespace NotebookApi.Controllers
{
    [ApiController]
    [Route("notes")]
    [Authorize]
    public class NotesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public NotesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Note>>> GetNotes()
        {
            var userId = GetUserId();
            return await _context.Notes.Where(n => n.UserId == userId).ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Note>> GetNote(int id)
        {
            var userId = GetUserId();
            var note = await _context.Notes.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);

            if (note == null)
            {
                return NotFound();
            }

            return note;
        }

        [HttpPost]
        public async Task<ActionResult<Note>> CreateNote(NoteDto request)
        {
            var userId = GetUserId();
            var note = new Note
            {
                Content = request.Content,
                UserId = userId
            };

            _context.Notes.Add(note);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetNote), new { id = note.Id }, note);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateNote(int id, NoteDto request)
        {
            var userId = GetUserId();
            Console.WriteLine($"DEBUG: UpdateNote request. NoteId: {id}, UserId: {userId}");

            var allNotes = await _context.Notes.ToListAsync();
            Console.WriteLine($"DEBUG: Total notes in DB: {allNotes.Count}");
            foreach (var n in allNotes) Console.WriteLine($" - DB Note: {n.Id}, Owner: {n.UserId}");

            var note = await _context.Notes.FirstOrDefaultAsync(n => n.Id == id);

            if (note == null)
            {
                Console.WriteLine("DEBUG: Note does not exist at all.");
                return NotFound();
            }

            if (note.UserId != userId)
            {
                Console.WriteLine($"DEBUG: Note found but belongs to {note.UserId}, not {userId}. Returning Forbid.");
                return Forbid();
            }

            note.Content = request.Content;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteNote(int id)
        {
            var userId = GetUserId();
            var note = await _context.Notes.FirstOrDefaultAsync(n => n.Id == id);

            if (note == null)
            {
                return NotFound();
            }

            if (note.UserId != userId)
            {
                return Forbid();
            }

            _context.Notes.Remove(note);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private int GetUserId()
        {
            // Since we cleared default mapping, looking for 'sub' directly
            var subRequest = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
            if (subRequest == null)
            {
                // Fallback if mapping persisted somehow
                subRequest = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            }
            return int.Parse(subRequest!);
        }
    }

    public class NoteDto
    {
        public string Content { get; set; } = string.Empty;
    }
}
