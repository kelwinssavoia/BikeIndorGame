// macOS serial transport. Open and reads are non-blocking; framing is handled by Unity.
#include <termios.h>
#include <fcntl.h>
#include <errno.h>
#include <unistd.h>
int bike_open(const char *path) {
    int fd = open(path, O_RDWR | O_NOCTTY | O_NONBLOCK);
    if (fd < 0) return -1;
    struct termios cfg;
    if (tcgetattr(fd, &cfg)) { close(fd); return -1; }
    cfmakeraw(&cfg);
    cfsetspeed(&cfg, B115200);
    cfg.c_cflag |= CLOCAL | CREAD;
    cfg.c_cc[VMIN] = 0;
    cfg.c_cc[VTIME] = 0;
    if (tcsetattr(fd, TCSANOW, &cfg)) { close(fd); return -1; }
    tcflush(fd, TCIFLUSH);
    return fd;
}
int bike_read(int fd, unsigned char *data, int size) {
    int n = (int)read(fd, data, size);
    return n < 0 && (errno == EAGAIN || errno == EINTR) ? 0 : n;
}
void bike_close(int fd) { close(fd); }
