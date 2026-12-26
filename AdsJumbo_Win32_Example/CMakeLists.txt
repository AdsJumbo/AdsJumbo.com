cmake_minimum_required(VERSION 3.20)
project(AdsJumboWin32Example LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# The WebView2 SDK is a NuGet package (a zip file); CMake downloads and unpacks it.
set(WEBVIEW2_VERSION "1.0.2903.40")
include(FetchContent)
FetchContent_Declare(webview2
    URL "https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2/${WEBVIEW2_VERSION}"
    DOWNLOAD_EXTRACT_TIMESTAMP TRUE)
FetchContent_MakeAvailable(webview2)

if(CMAKE_GENERATOR_PLATFORM MATCHES "ARM64" OR CMAKE_SYSTEM_PROCESSOR MATCHES "ARM64")
    set(WEBVIEW2_ARCH arm64)
elseif(CMAKE_SIZEOF_VOID_P EQUAL 8)
    set(WEBVIEW2_ARCH x64)
else()
    set(WEBVIEW2_ARCH x86)
endif()

add_executable(AdsJumboWin32Example WIN32 main.cpp)
target_compile_definitions(AdsJumboWin32Example PRIVATE UNICODE _UNICODE)
target_include_directories(AdsJumboWin32Example PRIVATE "${webview2_SOURCE_DIR}/build/native/include")
# Static loader: the .exe needs no WebView2Loader.dll next to it.
target_link_libraries(AdsJumboWin32Example PRIVATE
    "${webview2_SOURCE_DIR}/build/native/${WEBVIEW2_ARCH}/WebView2LoaderStatic.lib"
    shell32 ole32 shlwapi version advapi32 user32)
