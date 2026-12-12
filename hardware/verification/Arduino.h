#pragma once

// Host-only Arduino shim for testing the real sketch without a physical ESP32.
// This directory is not part of the Arduino sketch and does not target the board.
#include <cstdint>
#include <cstdarg>
#include <cstdio>
#include <string>
#include <vector>

#define IRAM_ATTR
constexpr int INPUT_PULLUP = 2;
constexpr int FALLING = 3;
using portMUX_TYPE = int;
constexpr int portMUX_INITIALIZER_UNLOCKED = 0;
inline void portENTER_CRITICAL_ISR(portMUX_TYPE*) {}
inline void portEXIT_CRITICAL_ISR(portMUX_TYPE*) {}
inline void portENTER_CRITICAL(portMUX_TYPE*) {}
inline void portEXIT_CRITICAL(portMUX_TYPE*) {}

inline uint64_t fakeTimeUs = 0;
inline int configuredPin = -1, configuredMode = -1, interruptPin = -1, interruptMode = -1;
inline void (*interruptHandler)() = nullptr;
inline uint32_t micros() { return static_cast<uint32_t>(fakeTimeUs); }
inline uint32_t millis() { return static_cast<uint32_t>(fakeTimeUs / 1000); }
inline void pinMode(int pin, int mode) { configuredPin = pin; configuredMode = mode; }
inline int digitalPinToInterrupt(int pin) { return pin; }
inline void attachInterrupt(int pin, void (*handler)(), int mode) {
  interruptPin = pin;
  interruptHandler = handler;
  interruptMode = mode;
}

struct SerialStub {
  int baud = 0, space = 128;
  std::vector<std::string> packets;
  void begin(int value) { baud = value; }
  int availableForWrite() const { return space; }
  void printf(const char* format, ...) {
    char buffer[128];
    va_list args;
    va_start(args, format);
    std::vsnprintf(buffer, sizeof(buffer), format, args);
    va_end(args);
    packets.emplace_back(buffer);
  }
};
inline SerialStub Serial;
