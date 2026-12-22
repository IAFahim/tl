#define _GNU_SOURCE
#include <dlfcn.h>
#include <pthread.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/mman.h>
#include <unistd.h>
#define SPACE (1ull << 42)
#define PAGE 4096ull
#define MOST (1 << 22)
typedef struct { uint8_t *at; size_t size; size_t pages; uint8_t *base; int live; } Block;
static uint8_t *space, *next; static Block *blocks; static int count, live, start_side, off, broken; static long bytes;
static pthread_mutex_t gate = PTHREAD_MUTEX_INITIALIZER;
static void *(*real_aligned)(size_t, size_t); static void (*real_free)(void *);
__attribute__((constructor)) static void init(void) {
    real_aligned = dlsym(RTLD_NEXT, "aligned_alloc"); real_free = dlsym(RTLD_NEXT, "free");
    const char *side = getenv("FENCE"); start_side = side && !strcmp(side, "start"); off = side && !strcmp(side, "off");
    space = next = mmap(0, SPACE, PROT_NONE, MAP_PRIVATE | MAP_ANONYMOUS | MAP_NORESERVE, -1, 0);
    blocks = mmap(0, MOST * sizeof(Block), PROT_READ | PROT_WRITE, MAP_PRIVATE | MAP_ANONYMOUS | MAP_NORESERVE, -1, 0);
    if (space == MAP_FAILED || blocks == MAP_FAILED) { perror("fence"); _exit(9); }
}
void *aligned_alloc(size_t alignment, size_t size) {
    if (off || alignment != 64 || !space) return real_aligned(alignment, size);
    pthread_mutex_lock(&gate);
    size_t body = (size + PAGE - 1) / PAGE; if (!body) body = 1;
    uint8_t *base = next + PAGE; next += (body + 1) * PAGE;
    if (count == MOST || next + PAGE > space + SPACE) { fprintf(stderr, "fence full\n"); _exit(9); }
    if (mprotect(base, body * PAGE, PROT_READ | PROT_WRITE)) { perror("fence mprotect"); _exit(9); }
    memset(base, 0xA5, body * PAGE);
    uint8_t *at = start_side ? base : (uint8_t *)((uintptr_t)(base + body * PAGE - size) & ~63ull);
    blocks[count++] = (Block){ at, size, body, base, 1 }; live++; bytes += size;
    pthread_mutex_unlock(&gate);
    return at;
}
static Block *find(uint8_t *at) {
    int lo = 0, hi = count - 1;
    while (lo <= hi) { int m = (lo + hi) / 2; if (blocks[m].base + blocks[m].pages * PAGE <= at) lo = m + 1; else if (blocks[m].base > at) hi = m - 1; else return blocks + m; }
    return 0;
}
static void slack(Block *b) {
    for (uint8_t *p = b->at + b->size; p < b->base + b->pages * PAGE; p++) if (*p != 0xA5) { fprintf(stderr, "FENCE overrun: block of %zu bytes written at +%zu\n", b->size, (size_t)(p - b->at)); broken++; break; }
    for (uint8_t *p = b->base; p < b->at; p++) if (*p != 0xA5) { fprintf(stderr, "FENCE underrun: block of %zu bytes written at -%zu\n", b->size, (size_t)(b->at - p)); broken++; break; }
}
void free(void *p) {
    uint8_t *at = p;
    if (!space || at < space || at >= space + SPACE) { real_free(p); return; }
    pthread_mutex_lock(&gate);
    Block *b = find(at);
    if (!b || b->at != at || !b->live) { fprintf(stderr, "FENCE bad free %p (%s)\n", p, b && !b->live ? "freed twice" : "not a block"); broken++; pthread_mutex_unlock(&gate); return; }
    slack(b); b->live = 0; live--; bytes -= b->size;
    madvise(b->base, b->pages * PAGE, MADV_DONTNEED); mprotect(b->base, b->pages * PAGE, PROT_NONE);
    pthread_mutex_unlock(&gate);
}
int fence_live(void) { return live; }
long fence_bytes(void) { return bytes; }
int fence_broken(void) { pthread_mutex_lock(&gate); for (int i = 0; i < count; i++) if (blocks[i].live) slack(blocks + i); pthread_mutex_unlock(&gate); return broken; }
int fence_count(void) { return count; }
void fence_list(int from) { int shown = 0; for (int i = from; i < count && shown < 12; i++) if (blocks[i].live) { fprintf(stderr, "  leaked block %d: %zu bytes\n", i, blocks[i].size); shown++; } }
