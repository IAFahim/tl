// LD_PRELOAD guard allocator for tl's native blocks: every aligned_alloc gets its own pages, ends at an unmapped page,
// starts filled with 0xA5, and is unmapped for good on free. Reads past the end, reads after free and double frees fault at once.
// GUARD_LEFT=1 puts the block at the start of its pages instead, with an unmapped page before it.
#define _GNU_SOURCE
#include <dlfcn.h>
#include <pthread.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/mman.h>
#define PAGE 4096ul
#define ARENA (1ul << 45)
#define GAP (80 * PAGE)
static char *arena, *next; static int left = -1; static long live, liveBytes, total;
static pthread_mutex_t gate = PTHREAD_MUTEX_INITIALIZER;
static void (*real_free)(void *);
static void *(*real_realloc)(void *, size_t);
typedef struct { size_t pages, size; uint64_t magic; } Head;
static void init(void) {
    if (arena) return;
    real_free = dlsym(RTLD_NEXT, "free");
    real_realloc = dlsym(RTLD_NEXT, "realloc");
    left = getenv("GUARD_LEFT") != NULL;
    next = arena = mmap(NULL, ARENA, PROT_NONE, MAP_PRIVATE | MAP_ANONYMOUS | MAP_NORESERVE, -1, 0);
}
void *aligned_alloc(size_t alignment, size_t size) {
    pthread_mutex_lock(&gate);
    init();
    size_t body = (size + PAGE - 1) / PAGE * PAGE;
    if (body == 0) body = PAGE;
    char *head = next, *data = head + PAGE + GAP;
    next = data + body + GAP;
    live++; total++; liveBytes += size;
    pthread_mutex_unlock(&gate);
    if (next > arena + ARENA) { fprintf(stderr, "guard: arena used up\n"); abort(); }
    mprotect(head, PAGE, PROT_READ | PROT_WRITE);
    if (mprotect(data, body, PROT_READ | PROT_WRITE)) { fprintf(stderr, "guard: too many maps\n"); abort(); }
    *(Head *)head = (Head){ body, size, 0x5AFE5AFE };
    memset(data, 0xA5, body);
    size_t shift = left ? 0 : (body - size) / alignment * alignment;
    return data + shift;
}
int posix_memalign(void **out, size_t alignment, size_t size) { *out = aligned_alloc(alignment, size); return 0; }
static char *headOf(char *p) { char *page = (char *)((uintptr_t)p / PAGE * PAGE); return page - GAP - PAGE; }
void free(void *p) {
    char *c = p;
    if (!arena || c < arena || c >= arena + ARENA) { if (!real_free) real_free = dlsym(RTLD_NEXT, "free"); real_free(p); return; }
    Head *h = (Head *)headOf(c);
    if (h->magic != 0x5AFE5AFE) { fprintf(stderr, "guard: bad free %p\n", p); abort(); }
    size_t body = h->pages, size = h->size;
    pthread_mutex_lock(&gate); live--; liveBytes -= size; pthread_mutex_unlock(&gate);
    mmap((char *)h, PAGE + GAP + body, PROT_NONE, MAP_PRIVATE | MAP_ANONYMOUS | MAP_NORESERVE | MAP_FIXED, -1, 0);
}
void guard_stats(long *out) { out[0] = live; out[1] = liveBytes; out[2] = total; }
