#!/bin/sh
# Builds cardinal_vpx.dll (Windows, x86-64) and libcardinal_vpx.so (this
# Linux, for the tests) from libvpx 1.14.1, static, without assembly: VP8
# only, real time only. Needs git, make and x86_64-w64-mingw32-gcc; no nasm,
# yasm or mingw C++ (libvpx's one C++ file, the RTC rate-control wrapper, is
# not used by the codec interface and is built empty).
#   native/vpx/build.sh <work folder>
# The DLL lands in src/Cardinal.Windows, which copies it beside the window
# (and so into the MSI) with libvpx's LICENSE and PATENTS, kept here.
set -eu
work=$(realpath -m "$1")
here=$(cd "$(dirname "$0")" && pwd)
app="$here/../../src/Cardinal.Windows"
mkdir -p "$work"
[ -d "$work/libvpx" ] || git clone --depth 1 --branch v1.14.1 https://chromium.googlesource.com/webm/libvpx "$work/libvpx"
opts="--target=generic-gnu --enable-static --disable-shared --disable-vp9 --disable-examples
  --disable-tools --disable-docs --disable-unit-tests --enable-realtime-only --enable-pic"
mkdir -p "$work/bin" "$work/win" "$work/linux"
cat > "$work/bin/x86_64-w64-mingw32-g++" <<'X'
#!/bin/sh
out=""
while [ $# -gt 0 ]; do case "$1" in -o) out="$2"; shift;; esac; shift; done
exec x86_64-w64-mingw32-gcc -x c -c /dev/null -o "$out"
X
chmod +x "$work/bin/x86_64-w64-mingw32-g++"
if [ ! -f "$work/win/inst/lib/libvpx.a" ]; then
  (cd "$work/win" && CROSS=x86_64-w64-mingw32- "$work/libvpx/configure" $opts --prefix="$work/win/inst" >/dev/null &&
    PATH="$work/bin:$PATH" make -j8 install >/dev/null)
fi
if [ ! -f "$work/linux/inst/lib/libvpx.a" ]; then
  (cd "$work/linux" && "$work/libvpx/configure" $opts --prefix="$work/linux/inst" >/dev/null && make -j8 install >/dev/null)
fi
x86_64-w64-mingw32-gcc -O2 -shared -o "$app/cardinal_vpx.dll" "$here/cardinal_vpx.c" \
  -I"$work/win/inst/include" "$work/win/inst/lib/libvpx.a" \
  -static -static-libgcc -Wl,--no-insert-timestamp -lpthread
x86_64-w64-mingw32-strip "$app/cardinal_vpx.dll"
gcc -O2 -shared -fPIC -fvisibility=hidden -o "$work/libcardinal_vpx.so" "$here/cardinal_vpx.c" \
  -I"$work/linux/inst/include" "$work/linux/inst/lib/libvpx.a" -lpthread -lm
cmp -s "$work/libvpx/LICENSE" "$here/libvpx-LICENSE.txt" || echo "libvpx's LICENSE changed: copy it here" >&2
cmp -s "$work/libvpx/PATENTS" "$here/libvpx-PATENTS.txt" || echo "libvpx's PATENTS changed: copy it here" >&2
echo "$app/cardinal_vpx.dll"
echo "$work/libcardinal_vpx.so (for the tests: CARDINAL_VPX=$work)"
