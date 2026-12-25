// The minstrels: turns a list of notes into a stereo recording. Every instrument is made from scratch here, no samples.
//   gcc -O3 -march=native -ffast-math band.c -o band -lm ; ./band notes.txt out.wav wet(0..1) echo(0..1)
// notes.txt, one a line:  time(s) length(s) instrument pitch(midi) loudness(0..1) pan(-1..1)
#include <stdio.h>
#include <stdlib.h>
#include <math.h>
#include <string.h>
#define SR 44100
#define PI2 6.283185307f
enum { LUTE, MUTE, BASS, FLUTE, GURDY, SHAWM, KICK, SNARE, TAMB, SHAKE, ZILL, TOM, RIM, DRIVE, DMUTE, BELL };
static unsigned sd = 7; static float rnd(void) { sd = sd * 1664525u + 1013904223u; return (int)sd / 2147483648.f; }
static float *bus[3][2]; static long N;   // 0 dry clean, 1 the driven lute's own bus, 2 what goes to the hall
typedef struct { float b0, b1, b2, a1, a2, x1, x2, y1, y2; } Bq;
static float bq(Bq *f, float x) { float y = f->b0 * x + f->b1 * f->x1 + f->b2 * f->x2 - f->a1 * f->y1 - f->a2 * f->y2; f->x2 = f->x1; f->x1 = x; f->y2 = f->y1; f->y1 = y + 1e-20f; return y; }
static Bq mk(int t, float fr, float q, float db) {   // 0 low, 1 high, 2 band, 3 peak
  float w = PI2 * fr / SR, c = cosf(w), al = sinf(w) / (2 * q), A = powf(10, db / 40), a0; Bq f = {0};
  if (t == 0) { a0 = 1 + al; f.b0 = f.b2 = (1 - c) / 2 / a0; f.b1 = (1 - c) / a0; f.a1 = -2 * c / a0; f.a2 = (1 - al) / a0; }
  else if (t == 1) { a0 = 1 + al; f.b0 = f.b2 = (1 + c) / 2 / a0; f.b1 = -(1 + c) / a0; f.a1 = -2 * c / a0; f.a2 = (1 - al) / a0; }
  else if (t == 2) { a0 = 1 + al; f.b0 = al / a0; f.b2 = -al / a0; f.a1 = -2 * c / a0; f.a2 = (1 - al) / a0; }
  else { a0 = 1 + al / A; f.b0 = (1 + al * A) / a0; f.b1 = f.a1 = -2 * c / a0; f.b2 = (1 - al * A) / a0; f.a2 = (1 - al / A) / a0; }
  return f;
}
static void put(int b, long i, float v, float pan, float send) { if (i < 0 || i >= N) return; float l = v * sqrtf(0.5f * (1 - pan)), r = v * sqrtf(0.5f * (1 + pan)); bus[b][0][i] += l; bus[b][1][i] += r; bus[2][0][i] += l * send; bus[2][1][i] += r * send; }
// a plucked string: a burst of noise going round and round, losing its brightness as it goes
static void pluck(int b, long at, float len, float f, float vel, float pan, float t60, float bright, float pos, float send) {
  float per = SR / f, S = 0.5f - 0.42f * bright; int n = (int)(per - S - 0.1f); float fr = per - S - n; if (fr < 0.1f) { n--; fr += 1; } float ap = (1 - fr) / (1 + fr), *d = calloc(n + 4, 4), lp = 0, prev = 0, ax = 0, ay = 0; int i, k = (int)(n * pos); if (k < 1) k = 1;
  float *e = calloc(n + 4, 4); for (i = 0; i < n; i++) { lp += (rnd() - lp) * (0.15f + 0.8f * bright * (0.55f + 0.45f * vel)); e[i] = lp; } for (i = 0; i < n; i++) d[i] = e[i] - 0.9f * e[(i + n - k) % n];
  float m = 0; for (i = 0; i < n; i++) m += d[i]; m /= n; float pk = 1e-6f; for (i = 0; i < n; i++) { d[i] -= m; if (fabsf(d[i]) > pk) pk = fabsf(d[i]); } for (i = 0; i < n; i++) d[i] /= pk;
  float rho = powf(0.001f, per / SR / t60); long T = (long)((len + 0.25f) * SR), rel = (long)(len * SR); int w = 0; Bq b1 = mk(3, 210, 1.2f, 4), b2 = mk(3, 520, 1.5f, 2.5f), b3 = mk(1, 70, 0.7f, 0);
  for (long j = 0; j < T; j++) { float x = d[w], y = rho * ((1 - S) * x + S * prev); prev = x; float o = ap * y + ax - ap * ay; ax = y; ay = o; d[w] = o; if (++w >= n) w = 0;
    float g = j > rel ? expf(-(j - rel) / (0.045f * SR)) : 1, v = bq(&b3, bq(&b2, bq(&b1, x))); put(b, at + j, v * g * vel * 0.5f, pan, send); }
  free(d); free(e);
}
static void flute(long at, float len, float f, float vel, float pan) {
  long T = (long)((len + 0.12f) * SR), off = (long)(len * SR); float ph = rnd() * 3, vp = 0; Bq n1 = mk(2, f * 1.0f, 6, 0), n2 = mk(2, fminf(f * 2.6f, 9000), 1.5f, 0); float vd = 0.9f + 0.2f * rnd();
  for (long j = 0; j < T; j++) { float t = j / (float)SR, a = 1 - expf(-t / 0.028f), r = j > off ? expf(-(j - off) / (0.035f * SR)) : 1, vb = fminf(1, fmaxf(0, (t - 0.16f) / 0.25f)); vp += PI2 * 5.3f * vd / SR; float v = sinf(vp) * vb;
    float bend = -0.018f * expf(-t / 0.03f); ph += PI2 * f * (1 + 0.0042f * v + bend) / SR; if (ph > PI2) ph -= PI2; float nz = rnd(), chiff = expf(-t / 0.03f);
    float s = sinf(ph) + 0.24f * sinf(2 * ph + 0.4f) * (0.7f + 0.5f * vel) + 0.11f * sinf(3 * ph) + 0.04f * sinf(4 * ph) + bq(&n1, nz) * (0.32f + 0.9f * chiff) + bq(&n2, nz) * (0.05f + 0.35f * chiff);
    put(0, at + j, s * a * r * (1 + 0.1f * v) * vel * 0.26f, pan, 0.55f); }
}
// a reed: many harmonics through the pipe's own voice; "buzz" for the hurdy-gurdy's rattling bridge
static void reed(long at, float len, float f, float vel, float pan, int gurdy) {
  long T = (long)((len + 0.1f) * SR), off = (long)(len * SR); int H = (int)fminf(gurdy ? 26 : 18, 9000 / f), h; float am[32], p1 = rnd() * 3, p2 = rnd() * 3, vp = 0, sum = 0; if (H < 1) H = 1;
  for (h = 1; h <= H; h++) { float fr = f * h, g = gurdy ? 1.f / h : 1.f / powf(h, 0.75f); if (!gurdy) g *= 0.35f + 1.5f * expf(-powf((fr - 1150) / 500, 2)) + 0.9f * expf(-powf((fr - 2900) / 700, 2)); else g *= 0.6f + 0.8f * expf(-powf((fr - 900) / 600, 2)); am[h] = g; sum += g * g; }
  sum = 1 / sqrtf(sum); for (long j = 0; j < T; j++) { float t = j / (float)SR, a = 1 - expf(-t / (gurdy ? 0.02f : 0.022f)), r = j > off ? expf(-(j - off) / (0.03f * SR)) : 1; vp += PI2 * (gurdy ? 6.1f : 5.6f) / SR; float vb = sinf(vp) * fminf(1, fmaxf(0, (t - 0.14f) / 0.2f)) * (gurdy ? 0.0015f : 0.006f);
    p1 += PI2 * f * (1 + vb + (gurdy ? 0.0013f : 0)) / SR; if (p1 > PI2) p1 -= PI2; float s = 0, s1 = sinf(p1), c1 = cosf(p1), sh = s1, ch = c1; for (h = 1; h <= H; h++) { s += am[h] * sh; float q = sh * c1 + ch * s1; ch = ch * c1 - sh * s1; sh = q; }
    if (gurdy) { p2 += PI2 * f * 0.9982f / SR; if (p2 > PI2) p2 -= PI2; s1 = sinf(p2); c1 = cosf(p2); sh = s1; ch = c1; for (h = 1; h <= H; h++) { s += 0.8f * am[h] * sh; float q = sh * c1 + ch * s1; ch = ch * c1 - sh * s1; sh = q; } s *= 0.6f; s += rnd() * 0.12f * expf(-t / 0.05f); }
    put(0, at + j, tanhf(s * sum * 1.6f) * a * r * vel * (gurdy ? 0.2f : 0.27f), pan, gurdy ? 0.3f : 0.4f); }
}
static void drum(int k, long at, float vel, float pan, int midi) {
  float T = k == KICK ? 0.42f : k == TOM ? 0.5f : k == SNARE ? 0.26f : k == ZILL ? 1.8f : k == TAMB ? 0.13f : k == RIM ? 0.07f : 0.09f, ph = 0; Bq hp = mk(1, k == SNARE ? 1500 : k == SHAKE ? 5200 : 6200, 0.8f, 0), bp = mk(2, k == RIM ? 1900 : 7800, 2.2f, 0); float z[7], zp[7] = {0}; static const float zr[7] = {1, 1.483f, 1.932f, 2.546f, 2.63f, 3.12f, 3.77f}; int q; for (q = 0; q < 7; q++) z[q] = (k == ZILL ? 2650 : 4300) * zr[q] * (1 + 0.006f * rnd());
  float base = k == KICK ? 50 : k == TOM ? 440 * powf(2, (midi - 69) / 12.f) : 186; for (long j = 0; j < T * SR; j++) { float t = j / (float)SR, s = 0, n = rnd();
    if (k == KICK) { ph += PI2 * (base + 95 * expf(-t / 0.028f)) / SR; s = sinf(ph) * expf(-t / 0.13f) * 1.25f + n * 0.35f * expf(-t / 0.005f); s = tanhf(s * 1.3f) * 0.8f; }
    else if (k == TOM) { ph += PI2 * base * (1 + 0.45f * expf(-t / 0.03f)) / SR; s = (sinf(ph) + 0.3f * sinf(ph * 1.59f)) * expf(-t / 0.16f) + n * 0.22f * expf(-t / 0.012f); }
    else if (k == SNARE) { ph += PI2 * base * (1 + 0.25f * expf(-t / 0.015f)) / SR; s = (sinf(ph) + 0.55f * sinf(ph * 1.78f)) * expf(-t / 0.055f) * 0.75f + bq(&hp, n) * (0.62f * expf(-t / 0.075f) + 0.35f * expf(-t / 0.012f)); }
    else if (k == SHAKE) s = bq(&hp, n) * (1 - expf(-t / 0.012f)) * expf(-t / 0.028f) * 0.6f;
    else if (k == RIM) s = (bq(&bp, n) * 2.2f + sinf(PI2 * 1720 * t) * 0.6f) * expf(-t / 0.012f);
    else { float d = k == ZILL ? 0.42f : 0.032f; for (q = 0; q < 7; q++) { zp[q] += PI2 * z[q] / SR; s += sinf(zp[q]) * (k == ZILL ? expf(-t / (d / (1 + 0.35f * q))) : expf(-t / d)); } s = s * 0.1f + bq(&hp, n) * (k == ZILL ? 0.28f * expf(-t / 0.22f) : 0.4f * expf(-t / 0.03f)); }
    put(0, at + j, s * vel * (k == KICK ? 0.85f : k == SNARE ? 0.62f : k == TOM ? 0.44f : k == ZILL ? 0.6f : 0.75f), pan, k == KICK ? 0.05f : k == SNARE || k == TOM ? 0.28f : 0.14f); }
}
static void bell(long at, float f, float vel, float pan) { static const float r[6] = {0.5f, 1, 1.19f, 1.5f, 2.0f, 2.74f}, a[6] = {.5f, 1, .5f, .4f, .55f, .3f}, d[6] = {2.2f, 1.4f, 1, .8f, .7f, .4f}; for (long j = 0; j < 3 * SR; j++) { float t = j / (float)SR, s = 0; for (int q = 0; q < 6; q++) s += a[q] * sinf(PI2 * f * r[q] * t) * expf(-t / d[q]); put(0, at + j, s * vel * 0.2f * (1 - expf(-t / 0.002f)), pan, 0.6f); } }
int main(int c, char **v) {
  FILE *f = fopen(v[1], "r"); float wet = atof(v[3]), echo = atof(v[4]), t, l, m, vel, pan, end = 0; int in; char ln[200];
  while (fgets(ln, 200, f)) if (sscanf(ln, "%f %f %d %f %f %f", &t, &l, &in, &m, &vel, &pan) == 6 && t + l > end) end = t + l; rewind(f);
  N = (long)((end + 2.2f) * SR); int b, ch; long i; for (b = 0; b < 3; b++) for (ch = 0; ch < 2; ch++) bus[b][ch] = calloc(N, 4);
  while (fgets(ln, 200, f)) { if (sscanf(ln, "%f %f %d %f %f %f", &t, &l, &in, &m, &vel, &pan) != 6) continue; long at = (long)(t * SR); float fr = 440 * powf(2, (m - 69) / 12);
    switch (in) {
      case LUTE: pluck(0, at, l, fr, vel * 1.75f, pan, 2.4f * powf(220 / fr, 0.35f), 0.72f, 0.14f, 0.35f); pluck(0, at + 130, l, fr * 1.0019f, vel * 1.2f, pan, 2.0f * powf(220 / fr, 0.35f), 0.8f, 0.12f, 0.35f); break;
      case MUTE: pluck(0, at, fminf(l, 0.13f), fr, vel * 1.35f, pan, 0.42f, 0.62f, 0.1f, 0.3f); pluck(0, at + 110, fminf(l, 0.13f), fr * 1.002f, vel * 0.85f, pan, 0.4f, 0.7f, 0.1f, 0.3f); break;
      case BASS: pluck(0, at, l, fr, vel * 1.15f, pan, 2.6f, 0.3f, 0.2f, 0.05f); { float ph = 0; for (long j = 0; j < l * SR + 3000; j++) { float q = j / (float)SR; ph += PI2 * fr / SR; put(0, at + j, sinf(ph) * (1 - expf(-q / 0.006f)) * expf(-q / 0.55f) * (q > l ? expf(-(q - l) / 0.02f) : 1) * vel * 0.3f, pan, 0); } } break;
      case DRIVE: pluck(1, at, l, fr, vel, pan, 3.2f, 0.75f, 0.13f, 0); break;
      case DMUTE: pluck(1, at, fminf(l, 0.12f), fr, vel, pan, 0.5f, 0.6f, 0.12f, 0); break;
      case FLUTE: flute(at, l, fr, vel, pan); break; case SHAWM: reed(at, l, fr, vel, pan, 0); break; case GURDY: reed(at, l, fr, vel, pan, 1); break; case BELL: bell(at, fr, vel, pan); break;
      default: drum(in, at, vel, pan, (int)m); } }
  // the driven lute: pushed hard into a wooden box
  for (ch = 0; ch < 2; ch++) { Bq h = mk(1, 95, 0.7f, 0), p = mk(3, 750, 0.9f, 4), lo = mk(0, 4300, 0.8f, 0), lo2 = mk(0, 5200, 0.7f, 0), pr = mk(3, 2400, 1.2f, 4); for (i = 0; i < N; i++) { float x = bq(&p, bq(&h, bus[1][ch][i])), y = tanhf(x * 7.5f + 0.18f) - 0.178f; y = bq(&lo2, bq(&lo, bq(&pr, y))) * 0.34f; bus[0][ch][i] += y; bus[2][ch][i] += y * 0.22f; } }
  // a slap of echo, then the hall
  long E = (long)(0.128f * SR); for (ch = 0; ch < 2; ch++) for (i = N - 1; i >= E; i--) bus[2][ch][i] += echo * 0.8f * bus[2][1 - ch][i - E]; 
  static const int cl[8] = {1557, 1617, 1491, 1422, 1277, 1356, 1188, 1116}, al[4] = {225, 556, 441, 341}; float pk = 0; float *out[2]; for (ch = 0; ch < 2; ch++) { out[ch] = malloc(N * 4); static float cb[8][2000], ab[4][800]; float st[8] = {0}; int ci[8] = {0}, ai[4] = {0}; memset(cb, 0, sizeof cb); memset(ab, 0, sizeof ab); Bq hp = mk(1, 220, 0.7f, 0);
    for (i = 0; i < N; i++) { float x = bq(&hp, bus[2][ch][i]) * 0.06f, s = 0; for (b = 0; b < 8; b++) { int L = cl[b] + ch * 23; float y = cb[b][ci[b]]; st[b] = y * 0.72f + st[b] * 0.28f; cb[b][ci[b]] = x + st[b] * 0.83f; if (++ci[b] >= L) ci[b] = 0; s += y; } for (b = 0; b < 4; b++) { int L = al[b] + ch * 23; float y = ab[b][ai[b]]; ab[b][ai[b]] = s + y * 0.5f; s = y - s; if (++ai[b] >= L) ai[b] = 0; } out[ch][i] = bus[0][ch][i] + s * wet * 3; } }
  for (i = 0; i < N; i++) for (ch = 0; ch < 2; ch++) if (fabsf(out[ch][i]) > pk) pk = fabsf(out[ch][i]);
  double rms = 0; for (i = 0; i < N; i++) rms += out[0][i] * out[0][i]; rms = sqrt(rms / N); float g = 0.17f / rms; 
  FILE *o = fopen(v[2], "wb"); int n = N * 4, x; short q; fwrite("RIFF", 1, 4, o); x = n + 36; fwrite(&x, 4, 1, o); fwrite("WAVEfmt ", 1, 8, o); x = 16; fwrite(&x, 4, 1, o); q = 1; fwrite(&q, 2, 1, o); q = 2; fwrite(&q, 2, 1, o); x = SR; fwrite(&x, 4, 1, o); x = SR * 4; fwrite(&x, 4, 1, o); q = 4; fwrite(&q, 2, 1, o); q = 16; fwrite(&q, 2, 1, o); fwrite("data", 1, 4, o); fwrite(&n, 4, 1, o);
  for (i = 0; i < N; i++) for (ch = 0; ch < 2; ch++) { float y = out[ch][i] * g; if (fabsf(y) > 0.6f) y = copysignf(0.6f + 0.38f * tanhf((fabsf(y) - 0.6f) / 0.38f), y); q = (short)(y * 32000); fwrite(&q, 2, 1, o); } fclose(o);
  printf("%s %.1fs peak %.2f rms %.3f\n", v[2], N / (float)SR, pk, rms); return 0; }
