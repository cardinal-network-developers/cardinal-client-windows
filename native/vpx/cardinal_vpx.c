/*
 * cardinal_vpx: libvpx's VP8 encoder and decoder behind a plain C API, so
 * that the window reaches them with P/Invoke and nothing else. Pictures go
 * in as I420 and come out as BGRA (what WPF shows); frames are whole VP8
 * frames, one per picture. RTP is done in C#.
 *
 * Built by build.sh, static against libvpx (BSD; its LICENSE and PATENTS go
 * beside the DLL).
 */
#include <stdint.h>
#include <stdlib.h>
#include <string.h>

#include "vpx/vp8cx.h"
#include "vpx/vp8dx.h"
#include "vpx/vpx_decoder.h"
#include "vpx/vpx_encoder.h"

#ifdef _WIN32
#define API __declspec(dllexport)
#else
#define API __attribute__((visibility("default")))
#endif

typedef struct cv_enc {
  vpx_codec_ctx_t codec;
  vpx_image_t image;
  int width, height;
} cv_enc;

typedef struct cv_dec {
  vpx_codec_ctx_t codec;
  vpx_image_t *last;
} cv_dec;

API int cv_version(void) { return 1; }

/* An encoder for real time: no frames held back, a constant rate, a key
 * picture at least every `key_every` pictures. Null if libvpx says no. */
API cv_enc *cv_enc_new(int width, int height, int fps, int kbps, int key_every) {
  vpx_codec_enc_cfg_t cfg;
  cv_enc *e;
  if (vpx_codec_enc_config_default(vpx_codec_vp8_cx(), &cfg, 0) != VPX_CODEC_OK) return NULL;
  cfg.g_w = (unsigned)width;
  cfg.g_h = (unsigned)height;
  cfg.g_timebase.num = 1;
  cfg.g_timebase.den = fps;
  cfg.rc_target_bitrate = (unsigned)kbps;
  cfg.rc_end_usage = VPX_CBR;
  cfg.g_lag_in_frames = 0;
  cfg.g_error_resilient = VPX_ERROR_RESILIENT_DEFAULT;
  cfg.g_threads = 2;
  cfg.rc_dropframe_thresh = 0;
  cfg.rc_buf_initial_sz = 500;
  cfg.rc_buf_optimal_sz = 600;
  cfg.rc_buf_sz = 1000;
  cfg.rc_min_quantizer = 4;
  cfg.rc_max_quantizer = 56;
  cfg.kf_mode = VPX_KF_AUTO;
  cfg.kf_min_dist = 0;
  cfg.kf_max_dist = (unsigned)key_every;
  e = calloc(1, sizeof *e);
  if (!e) return NULL;
  if (vpx_codec_enc_init(&e->codec, vpx_codec_vp8_cx(), &cfg, 0) != VPX_CODEC_OK) {
    free(e);
    return NULL;
  }
  vpx_codec_control(&e->codec, VP8E_SET_CPUUSED, 8);
  vpx_codec_control(&e->codec, VP8E_SET_STATIC_THRESHOLD, 1);
  vpx_codec_control(&e->codec, VP8E_SET_NOISE_SENSITIVITY, 0);
  e->width = width;
  e->height = height;
  return e;
}

/* Encodes one I420 picture (width*height luma, then the two quarter-size
 * chroma planes). Writes the frame into `out` and returns its length, 0 if
 * the encoder made none, -1 on failure, or -(length) - 2 if `out` is too
 * small. `*key` says whether it is a key picture. */
API int cv_enc_encode(cv_enc *e, const uint8_t *i420, int64_t pts, int force_key,
                      uint8_t *out, int cap, int *key) {
  const vpx_codec_cx_pkt_t *pkt;
  vpx_codec_iter_t iter = NULL;
  int n = 0, w = e->width, h = e->height;
  vpx_img_wrap(&e->image, VPX_IMG_FMT_I420, (unsigned)w, (unsigned)h, 1, (unsigned char *)i420);
  if (vpx_codec_encode(&e->codec, &e->image, pts, 1, force_key ? VPX_EFLAG_FORCE_KF : 0,
                       VPX_DL_REALTIME) != VPX_CODEC_OK)
    return -1;
  *key = 0;
  while ((pkt = vpx_codec_get_cx_data(&e->codec, &iter)) != NULL) {
    if (pkt->kind != VPX_CODEC_CX_FRAME_PKT || n != 0) continue;
    if ((int)pkt->data.frame.sz > cap) return -(int)pkt->data.frame.sz - 2;
    memcpy(out, pkt->data.frame.buf, pkt->data.frame.sz);
    n = (int)pkt->data.frame.sz;
    *key = (pkt->data.frame.flags & VPX_FRAME_IS_KEY) != 0;
  }
  return n;
}

API void cv_enc_free(cv_enc *e) {
  if (!e) return;
  vpx_codec_destroy(&e->codec);
  free(e);
}

API cv_dec *cv_dec_new(void) {
  cv_dec *d = calloc(1, sizeof *d);
  vpx_codec_dec_cfg_t cfg = {0};
  if (!d) return NULL;
  cfg.threads = 2;
  if (vpx_codec_dec_init(&d->codec, vpx_codec_vp8_dx(), &cfg, 0) != VPX_CODEC_OK) {
    free(d);
    return NULL;
  }
  return d;
}

static uint8_t clamp(int v) { return (uint8_t)(v < 0 ? 0 : v > 255 ? 255 : v); }

/* Decodes one VP8 frame. Returns 1 if it made a picture, with its size in
 * `*width` and `*height` (cv_dec_picture then gives it), 0 if it made none,
 * or -1 if the frame would not decode. */
API int cv_dec_decode(cv_dec *d, const uint8_t *frame, int len, int *width, int *height) {
  vpx_codec_iter_t iter = NULL;
  vpx_image_t *img;
  d->last = NULL;
  if (vpx_codec_decode(&d->codec, frame, (unsigned)len, NULL, 0) != VPX_CODEC_OK) return -1;
  while ((img = vpx_codec_get_frame(&d->codec, &iter)) != NULL) d->last = img;
  if (!d->last || d->last->fmt != VPX_IMG_FMT_I420) {
    d->last = NULL;
    return 0;
  }
  *width = (int)d->last->d_w;
  *height = (int)d->last->d_h;
  return 1;
}

/* The picture the last frame made, as BGRA (width*height*4 bytes). Returns 0,
 * or -1 if there is none or `bgra` is too small. */
API int cv_dec_picture(cv_dec *d, uint8_t *bgra, int cap) {
  const vpx_image_t *last = d->last;
  unsigned x, y;
  if (!last || (int64_t)last->d_w * last->d_h * 4 > cap) return -1;
  for (y = 0; y < last->d_h; y++) {
    const uint8_t *py = last->planes[0] + y * last->stride[0];
    const uint8_t *pu = last->planes[1] + (y / 2) * last->stride[1];
    const uint8_t *pv = last->planes[2] + (y / 2) * last->stride[2];
    uint8_t *o = bgra + (size_t)y * last->d_w * 4;
    for (x = 0; x < last->d_w; x++) {
      /* BT.601, limited range: what VP8 carries. */
      int c = 298 * (py[x] - 16), u = pu[x / 2] - 128, v = pv[x / 2] - 128;
      o[4 * x + 0] = clamp((c + 516 * u + 128) >> 8);
      o[4 * x + 1] = clamp((c - 100 * u - 208 * v + 128) >> 8);
      o[4 * x + 2] = clamp((c + 409 * v + 128) >> 8);
      o[4 * x + 3] = 255;
    }
  }
  return 0;
}

API void cv_dec_free(cv_dec *d) {
  if (!d) return;
  vpx_codec_destroy(&d->codec);
  free(d);
}
