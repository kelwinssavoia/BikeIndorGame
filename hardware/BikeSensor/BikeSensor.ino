// ESP32 WROOM DevKit: dry contact between GPIO27 and GND.
#include <Arduino.h>
constexpr int contact = 27;
constexpr uint32_t debounceUs = 25000;
portMUX_TYPE lock = portMUX_INITIALIZER_UNLOCKED;
volatile uint32_t count = 0, lastUs = 0, periodUs = 0;
void IRAM_ATTR pulse() {
  uint32_t now = micros();
  portENTER_CRITICAL_ISR(&lock);
  uint32_t delta = now - lastUs;
  if (delta >= debounceUs) {
    periodUs = count ? delta : 0;
    lastUs = now;
    ++count;
  }
  portEXIT_CRITICAL_ISR(&lock);
}
void setup() {
  Serial.begin(115200);
  pinMode(contact, INPUT_PULLUP);
  attachInterrupt(digitalPinToInterrupt(contact), pulse, FALLING);
}
void loop() {
  static uint32_t sent = 0;
  uint32_t now = millis();
  if (now - sent < 100 || Serial.availableForWrite() < 58) return;
  sent = now;
  portENTER_CRITICAL(&lock);
  uint32_t n = count, p = periodUs, age = micros() - lastUs;
  portEXIT_CRITICAL(&lock);
  uint32_t timeout = constrain(p * 2ULL, 1500000ULL, 8000000ULL);
  static uint32_t previousCount = 0;
  static bool moving = false;
  if (n != previousCount) { moving = p >= debounceUs && p <= 8000000; previousCount = n; }
  if (age >= timeout) moving = false;
  Serial.printf("BIKE1,%lu,%lu,%lu,%u\n", (unsigned long)now, (unsigned long)n, (unsigned long)p, moving ? 1 : 0);
}
