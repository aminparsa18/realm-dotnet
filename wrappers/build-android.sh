#!/bin/bash

SCRIPT_DIRECTORY="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

REALM_CMAKE_CONFIGURATION=Debug
EXTRA_CMAKE_ARGS=""

for i in "$@"
do
case $i in
  -a=*|--ARCH=*)
    ARCH="${i#*=}"
    shift
  ;;
  -c=*|--configuration=*)
    REALM_CMAKE_CONFIGURATION="${i#*=}"
    shift
  ;;
  *)
    EXTRA_CMAKE_ARGS="$EXTRA_CMAKE_ARGS $i"
  ;;
esac
done

function build() {
  # Disable pkg-config: FindOpenSSL otherwise reads the *host's* openssl.pc and adds its static
  # deps (e.g. -l:libjitterentropy.a -lzstd on Ubuntu 26.04) to the prebuilt Android OpenSSL.
  REALM_CMAKE_SUBPLATFORM="Android/$1" bash "$SCRIPT_DIRECTORY"/build.sh -c=$REALM_CMAKE_CONFIGURATION -DCMAKE_TOOLCHAIN_FILE="${ANDROID_NDK_LATEST_HOME}/build/cmake/android.toolchain.cmake" -DANDROID_ABI=$1 -DCMAKE_DISABLE_FIND_PACKAGE_PkgConfig=ON $EXTRA_CMAKE_ARGS || return $?

  # install/strip only strips the installed copy; the build tree keeps the unstripped library (same Build ID).
  # Keep it, outside wrappers/build so it never reaches the NuGet package or the wrappers-android artifact,
  # so native crashes can be symbolicated with ndk-stack.
  if [[ "$REALM_CMAKE_CONFIGURATION" = "Release" ]]; then
    local symbols_dir="$SCRIPT_DIRECTORY/symbols/Android/Release-$1"
    mkdir -p "$symbols_dir" && cp "$SCRIPT_DIRECTORY/cmake/Android/$1/src/librealm-wrappers.so" "$symbols_dir/"
  fi
}

export REALM_CMAKE_CONFIGURATION
if [[ "$REALM_CMAKE_CONFIGURATION" = "Release" ]]; then
  export REALM_CMAKE_INSTALL_TARGET="install/strip"
fi

if [[ "$ARCH" ]]; then
  build $ARCH
else
  for arch in armeabi-v7a arm64-v8a x86 x86_64
  do
    build $arch
  done
fi