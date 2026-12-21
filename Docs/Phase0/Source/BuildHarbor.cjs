// 사용법은 상위 README의 타이틀 제작 원본 항목을 참고한다.
// 결과물은 지정 폴더에만 출력한다. 기존 Unity 에셋을 덮어쓰지 않는다.
const fs = require('fs'),
    path = require('path'),
    {
        PNG
    } = require("pngjs")
const repo = path.resolve(process.argv[2] || path.join(__dirname, '../../..'))
const dir = path.join(repo, 'Assets', 'AfterRiver')
const out = path.resolve(process.argv[3] || 'Motion4')
fs.mkdirSync(out, {
    recursive: true
})
const source = PNG.sync.read(fs.readFileSync(path.join(dir, "Art", "RiverTitle.png"))),
    pick = (x, y) => source.data.toString('hex', (y * 640 + x) * 2 * 4, (y * 640 + x) * 2 * 4 + 3);


// 팔레트와 도트 그리기. 같은 시드로 별과 잔물결의 위치를 재현한다.
let seed = 1729,
    rand = n => (seed = seed * 16807 % 2147483647) % n,
    round = Math.round,
    S = Math.sin,
    P = 2 * Math.PI
let parts = [],
    db = {},
    buf

function make(key, w, h, fn) {
    buf = new PNG({
        width: w,
        height: h
    });
    db[key] = parts.length;
    parts.push({
        key,
        w,
        h,
        buf
    });
    fn()
}

function dot(x, y, c, a = 255) {
    x = round(x);
    y = round(y);
    if (x < 0 || y < 0 || x >= buf.width || y >= buf.height || !c) return;
    let i = (y * buf.width + x) * 4;
    buf.data.writeUInt32BE(parseInt(c, 16) * 256 + a, i)
}

function box(x, y, w, h, c, a) {
    for (let i = 0; i < w; i++)
        for (let j = 0; j < h; j++) dot(x + i, y + j, c, a)
}

function line(x, y, u, v, c, a) {
    let n = Math.max(1, Math.abs(u - x), Math.abs(v - y));
    for (let i = 0; i <= n; i++) dot(x + (u - x) * i / n, y + (v - y) * i / n, c, a)
}

function disk(x, y, r, c, a = 255, h = r) {
    for (let j = -h; j <= h; j++) {
        let l = Math.floor(r * Math.sqrt(1 - j * j / (h * h)));
        box(x - l, y + j, 2 * l + 1, 1, c, a)
    }
}
const ink = '0b0e26',
    gold = 'ffad55',
    mist = '73dcdf',
    wax = 'ffefb8',
    cold = 'baffeb'
let lut = {
    '101633': '080d23',
    '105093': '122842',
    '114279': '111b38',
    '152149': '0b112c',
    '203984': '171d40',
    '355277': '253153',
    '384067': '303454',
    '643955': '512d47',
    '935453': '813f48',
    '1a636b': '164451',
    '2a8ca8': '246070',
    '3e68a2': '395276',
    '1b2d61': '131633',
    '073760': '10172f',
    '2d47a3': '262957',
    '0d62aa': '163251',
    '224a8b': '1b234b',
    '232c54': '151835',
    '281e3e': '150e26',
    '475ee3': '454178',
    '49304e': '352139',
    'fff5d0': wax,
    'b06750': 'a55946',
    'df935d': 'cd774c',
    '0876b8': '205170',
    'ad2b44': '8f243f',
    'e94a30': 'ce4830',
    '0688c2': '236382',
    '019aca': '215570',
    '7374a5': '51527c',
    '5d7caa': '455985',
    'ff896b': 'f57346',
    '9bb8cf': '6984a4',
    '90a5dd': '647cab'
}
const skip = '364fc1 7764cf a463bd fb7387 d361a3 5c66db'.split(' ')
// 원경과 고정 지형. 물, 구름과 전경은 서로 독립된 조각이다.
make('sky', 320, 100, () => {
    ;
    ['0e1231', '161943', '202150', '2b285d', '3f326e', '573876', '724071', '89446b', 'b45861'].forEach
        ((c, i) => {
            let y = [0, 10, 23, 34, 44, 53, 60, 66, 72][i];
            box(0, y, 320, 100 - y, c);
            for (let j = 0; j < 16; j++) box(rand(320), y - rand(4), rand(23), 1, c)
        })
    for (let i = 0; i < 95; i++) dot(rand(320), rand(53), i % 6 ? '7783bb' : 'cfbfc9')
    for (let r of [22, 17, 13, 10, 8]) disk(232, 20, r, r === 8 ? 'fff2c9' : 'eca1ad', 255)
    for (let y = 0; y < 44; y++)
        for (let x = 209; x < 256; x++) {
            let d = Math.hypot(x - 232, y - 20);
            if (d > 8 && d <= 22) {
                let c = d <= 10 ? 'a76a80' : d <= 13 ? '5f4271' : d <= 17 ? '403363' : y < 10 ?
                    '17173b' : y < 23 ? '22204e' : y < 34 ? '302759' : '3b2c63';
                dot(x, y, c)
            }
        }
    box(227, 24, 6, 1, 'ffd793');
    box(230, 26, 7, 1, 'ffd793')
})
make('bank', 320, 100, () => {
    for (let y = 0; y < 100; y++)
        for (let x = 0; x < 320; x++) {
            let c = pick(x, y);
            if (c === '364fc1' && y >= 60 && x < 219) c = '2d3065';
            if (c === '475ee3' && y >= 60) c = '373165';
            if (skip.includes(c) || x < 217 && y < 50 || x >= 217 && y < 32 && (x < 274 || x > 293 ||
                    y < 13) || x >= 291 && y < 31 && y >= 19) continue
            if (x < 217 && y < 60 && x < 93 && x < 20) continue
            dot(x, y, lut[c] || c)
        }
})
make('pine', 136, 62, () => {
    for (let y = 0; y < 62; y++)
        for (let x = 0; x < 135; x++) {
            let c = pick(x, y);
            if (skip.includes(c) || y > 27 && x > 100 || x > 17 && y > 49 || x > 30 && y > 34)
                continue;
            dot(x, y, lut[c] || c)
        }
})
make('pier', 124, 42, () => {
    for (let y = 100; y < 136; y++)
        for (let x = 196; x < 320; x++) {
            if (x < 218 && y < 108 && !(x >= 199 && x <= 205 && y >= 101) || x < 233 && y >= 116 && !(
                    x >= 199 && x <= 205 && y <= 122) || y >= 116 && !(x >= 236 && x <= 244 || x >=
                    264 && x <= 272 || x >= 291 && x <= 299 || x >= 312)) continue
            let c = pick(x, y);
            if (y >= 116 && ['019aca', '16d7c7', '02b3c7', '0688c2'].includes(c)) continue
            dot(x - 196, y - 100, lut[c] || c)
        }
    box(16, 15, 5, 11, '17142d');
    box(16, 15, 1, 11, '74384a')
})
make('river', 320, 80, () => {
    ['24446a', '203d63', '193557', '152b4c', '122241', '101a37', '0b1531'].forEach((c, i) => {
        let y = [0, 4, 11, 23, 39, 52, 67][i];
        box(0, y, 320, 80 - y, c);
        for (let j = 0; j < 35; j++) box(rand(320), y - rand(4), rand(12) + 3, 1, c)
    })
    for (let i = 0; i < 310; i++) {
        let y = rand(80);
        box(rand(320), y, rand(3 + Math.floor(y / 8)) + 1, 1, i % 2 ? '112442' : y < 25 ? '30517a' :
            '1c3357')
    }
})
for (let k = 0; k < 3; k++) make('cloud' + k, 114, 21, () => {
    let c = ['51396c', '292451', '18193c'][k],
        rim = ['975479', '523964', '302450'][k]
    for (let j = 0; j < 14; j++) {
        let x = rand(78) + 16,
            y = round(14 - Math.sin(x / 114 * 3.14) * rand(10));
        box(x - 14, y + 4, 34, 2, rim);
        disk(x, y, 11 + rand(14), c, 255, 3 + rand(4));
        box(x - 17, y + 2, 37, 2, c)
    }
    box(0, 14, 45, 1, c);
    box(45, 17, 69, 1, c);
    box(3, 18, 23, 1, rim)
})
make('fog', 160, 15, () => {
    for (let i = 0; i < 95; i++) {
        let x = rand(122) + 19,
            y = 6 + rand(8) - round(4 * Math.sin(x / 55));
        box(x - 18, y, rand(30) + 6, 1 + rand(2), '7fc3dc', 28 + rand(46))
    }
})
for (let i = 0; i < 12; i++) {
    make('wave' + i, 80, 36, () => {
        for (let j = 0; j < 30; j++) {
            let t = P * (i / 12 + j * .218);
            let x = 4 + (j * 43) % 67 + round(3 * S(t)),
                y = j * 17 % 34 + 1;
            let w = round((2 + S(t)) * ((j % 4) + 1));
            box(x, y, w, 1, j % 5 ? '43709a' : '66b7c4', 90 + round(75 * S(t + 1)));
            if (w > 7) box(x + 3, y + 1, 4, 1, '396089', 110)
        }
    })
    make('gold' + i, 26, 40, () => {
        for (let j = 0; j < 27; j++) {
            let y = j + Math.floor(j / 2),
                t = P * (i / 12 + j * .43);
            let w = 2 + round((1 + S(t)) * (4 - j * .11));
            box(13 - w / 2 + S(2 * t + .35) * 4, y, w, 1, j % 3 ? 'ed7949' : wax, round((220 - 6 *
                j) * (.8 + .2 * S(t))))
        }
    })
}
for (let i = 0; i < 6; i++) {
    make('crow' + i, 15, 11, () => {
        let end = [0, 2, 5, 9, 7, 3][i];
        line(6, 5, 2, end, ink);
        line(5, 5, 1, end, ink);
        line(8, 5, 13, end, ink);
        line(8, 6, 12, end, ink);
        box(5, 5, 5, 2, ink);
        box(3, 6, 4, 1, ink);
        box(9, 4, 2, 1, ink);
        dot(11, 5, ink)
    })
    make('flag' + i, 28, 13, () => {
        for (let x = 0; x < 26; x++) {
            let y = 2 + Math.floor(x * .15 + S(P * i / 6 - x * .3) * x * .07),
                h = Math.max(1, 7 - Math.floor(x * .25));
            box(x, y, 1, h, x < 14 ? 'a43342' : 'ba473c');
            dot(x, y, 'eb7940');
            if (x > 12) dot(x, y + h + 1, 'cb443c')
        }
    })
    make('fire' + i, 17, 21, () => {
        for (let r = 8; r > 0; r -= 2) disk(8, 13, r, '46fbd8', r === 8 ? 20 : r === 6 ? 40 : r ===
            4 ? 100 : 255);
        for (let j = 0; j < 9; j++) box(7 + S(i * 1.05 + j * .72) * j * .36, 13 - j, j < 6 ? 3 : 1, 1,
            j < 5 ? cold : '4ccccc');
        dot(10 + S(i) * 4, i % 4, '77efcc')
    })
}
make('light', 32, 32, () => {
    for (let r = 15; r > 0; r--) disk(15, 15, r, 'ff8134', round(200 * (1 - r / 16) ** 2))
})
make('star', 5, 5, () => {
    line(0, 2, 4, 2, mist);
    line(2, 0, 2, 4, mist);
    dot(2, 2, 'ffffff')
})
make('stones', 320, 30, () => {
    for (let [x, y, r] of [
            [4, 23, 15],
            [19, 19, 10],
            [36, 22, 15],
            [52, 32, 21],
            [70, 32, 9],
            [249, 33, 16],
            [269, 29, 12],
            [284, 26, 14],
            [316, 20, 19]
        ]) {
        disk(x, y, r, ink);
        disk(x - 2, y - 1, r - 2, '1a2549');
        disk(x + 2, y + 3, r - 3, '0a0f27');
        box(x - r / 2, y - r + 1, round(r * .8), 1, '34446a')
    }
})
for (let k = 0; k < 9; k++) make('reed' + k, 58, 47, () => {
    for (let j = 0; j < 24; j++) {
        let x = 23 + j % 7 - 3,
            h = 11 + (j * 13) % 28,
            a = (j * 17) % 39 - 19,
            p = x,
            q = 45
        for (let l = 1; l <= 6; l++) {
            let t = l / 6,
                u = x + (a + (k - 4) * 1.6) * t * t,
                v = 45 - h * t + Math.abs(a) * .51 * t * t;
            let c = j % 3 ? '0c162e' : '185268';
            if (l < 5) line(p + 1, q, u + 1, v, c);
            line(p, q, u, v, c);
            p = u;
            q = v
        }
        if (j === 3 || j === 8 || j === 15) {
            let b = a * .28 + (k - 4) * .8;
            line(p, q, p + b, q - 5, 'bfa18b');
            line(p + 1, q, p + b + 1, q - 5, 'ffd795');
            line(p + b, q - 5, p + 2 * b, q - 7, 'fadaaf')
        }
    }
})

// 배와 노는 사공의 발 위치를 기준으로 정렬한다.
make('boat', 104, 24, () => {
    for (let j = 0; j < 18; j++) {
        let l = j < 7 ? j * 2 : 10 + j * .76,
            r = 103 - l,
            top = j < 7
        box(l, j, r - l, 1, ink)
        if (j > 0 && j < 15) box(l + 2, j, r - l - 4, 1, ['2d1a37', '723749', '402340', '743742'][j %
            4
        ])
        if (top) box(l + 6, j, r - l - 12, 1, '000000', 0)
    }
    line(0, 0, 13, 7, gold);
    line(101, 0, 89, 7, gold);
    box(14, 7, 75, 1, 'fb9e53');
    box(16, 8, 73, 1, 'a45446')
    for (let j = 17; j < 90; j += 10) {
        box(j, 8, 2, 2, '5a2531');
        dot(j, 8, 'fde1a5')
    }
    box(21, 12, 25, 1, 'ac5b4a');
    box(78, 10, 8, 1, 'd08a58');
    box(9, 1, 1, 6, ink)
    box(83, 0, 2, 7, ink);
    box(79, 0, 9, 2, ink);
    box(80, 2, 7, 4, 'da4631');
    box(81, 2, 5, 3, wax)
})
make('shadow', 115, 12, () => {
    disk(57, 5, 46, '0a1029', 215, 5);
    box(26, 10, 36, 1, '232345');
    box(85, 9, 20, 1, '112446')
})
for (let i = 0; i < 16; i++) {
    make('paddle' + i, 60, 34, () => {
        let x = round(23 + 19 * Math.cos(P * i / 16)),
            y = round(27 + 5 * S(P * i / 16));
        let u = 34 + (34 - x) * .35
        line(u, 2, x, y, ink);
        line(u + 1, 2, x + 1, y, ink);
        line(u, 2, x, y - 1, 'd68a54')
        for (let n = 0; n < 3; n++) line(x + n, y, x * .74 + 34 * .26 + n, y - 5, n === 1 ? 'a45b43' :
            ink)
        box(32, 7, 5, 4, '392242');
        box(32, 7, 3, 2, 'da8052')
    })
    make('ring' + i, 56, 11, () => {
        let r = 4 + i * 1.43;
        for (let j = 0; j < 64; j++)
            if ((j + i) % 7 > 1) dot(28 + r * Math.cos(j * P / 64), 5 + r * .17 * S(j * P / 64), j %
                5 ? mist : wax, 220 - 13 * i)
        if (i < 6)
            for (let j = 0; j < 6; j++) dot(28 + (j - 3) * i, 3 - S(i * .63) * j, mist, 225)
    })
}
for (let i = 0; i < 7; i++) make('rest' + i, 60, 34, () => {
    let x = 42 + i * 2,
        y = 27 - i * 1.75,
        u = 34 + (34 - x) * .35
    line(u, 2 + i * 1.7, x, y, ink);
    line(u + 1, 2 + i * 1.7, x + 1, y, ink);
    line(u, 2 + i * 1.7, x, y - 1, 'd68a54')
    for (let n = 0; n < 3; n++) line(x, y + n, x - 3 - i, y - 5 + i * .72 + n, n === 1 ? 'a45b43' :
        ink)
})
let idle = PNG.sync.read(fs.readFileSync(path.join(dir, 'Animation/FerrymanIdle.png')))
for (let i = 0; i < 8; i++) make('pose' + i, 32, 40, () => PNG.bitblt(idle, buf, i * 32, 0, 32, 40, 0, 0))
let letters = [
    ["00000000011", "11111110011", "11111110011", "00111000011", "00111011111", "00111011111",
        "01101100011", "01101100011", "11000110011", "11000110011", "00000000011", "00000000011"
    ],
    ["00001110000", "00011111000", "01111011110", "11100000111", "00000000000", "11111111111",
        "11111111111", "00000000000", "00111111100", "01100000110", "01100000110", "00111111100"
    ],
    ["00111000011", "01101100011", "11000110011", "11000110011", "11000110011", "01101100011",
        "00111000011", "00000000011", "01100000000", "01100000000", "01111111111", "01111111111"
    ],
    ["01111001100", "11001101111", "11001101111", "11001101100", "11001101111", "01111001111",
        "00000001100", "00111111000", "01100001100", "01100001100", "01100001100", "00111111000"
    ],
    ["00001110000", "00001110000", "00011111000", "00111011100", "01110001110", "11100000111",
        "11000000011", "00001110000", "00001110000", "00001110000", "11111111111", "11111111111"
    ]
]

make('logo', 136, 32, () => {
    let points = [];
    letters.forEach((a, k) => a.forEach((r, j) => [...r].forEach((v, i) => {
        if (v === '1') points.push([3 + 25 * k + (k >= 2 ? 6 : 0) + 2 * i, 2 + 2 * j])
    })))
    for (let [x, y] of points) box(x - 2, y - 2, 6, 9, '0b0f29')
    for (let [x, y] of points) box(x, y + 2, 2, 3, '76334a')
    for (let [x, y] of points) box(x, y, 2, 2, y < 12 ? 'fffae2' : y < 19 ? 'ffdd97' : 'ffae51')
})
// 사방 두 칸씩 여유를 두고 높이순으로 배치한다.
let atlas = new PNG({
        width: 1024,
        height: 512
    }),
    ax = 2,
    ay = 2,
    rh = 0
for (let d of [...parts].sort((a, b) => b.h - a.h)) {
    if (ax + d.w + 2 > 1024) {
        ax = 2;
        ay += rh + 4;
        rh = 0
    }
    d.x = ax;
    d.y = ay;
    PNG.bitblt(d.buf, atlas, 0, 0, d.w, d.h, ax, ay);
    ax += d.w + 4;
    rh = Math.max(rh, d.h);
    delete d.buf
}
fs.writeFileSync(out + '/Harbor.png', PNG.sync.write(atlas))
// 0~119는 입항, 120~519는 정박이다. 모든 반복 동작은 20초에 맞춘다.
let frames = [],
    fps = 20,
    loopStart = 120
let wrap = x => x - Math.floor(x),
    sat = x => Math.max(0, Math.min(x, 1)),
    ease = x => sat(x) ** 2 * (3 - 2 * sat(x))
for (let f = 0; f < 520; f++) {
    let t = f / fps,
        q = t / 20,
        w = (n, p = 0) => S(q * n * P + p),
        idx = (n, count = 12, p = 0) => Math.floor(wrap(n * q + p + .000001) * count),
        values = []

    function put(key, x, y, a = 1) {
        let i = db[key],
            d = parts[i];
        if (!d) throw Error(key);
        if (x <= -d.w || x >= 320 || y <= -d.h || y >= 180 || a <= 0) return;
        values.push(i, round(x), round(y), round(255 * sat(a)))
    }
    put('sky', 0, 0)
    for (let i = 0; i < 6; i++) put('star', 97 + 31 * i, [39, 14, 26, 9, 44, 12][i], .28 + .28 * w(i + 3, i))
    for (let i = 0; i < 6; i++) {
        let x = wrap(q * (i % 3 === 2 ? 1 : 2) + i / 6) * 480 - 125;
        put('cloud' + i % 3, x, [47, 32, 20, 48, 37, 18][i], i % 3 === 2 ? .63 : .9)
    }
    let gust = .7 * w(4, .5) + .3 * w(9, 1)
    for (let i = 0; i < 4; i++) {
        let per = wrap(q + .32 - i * .043),
            x = 408 * per - 38
        put('crow' + idx(28 + i * 3, 6, i * .16), x, 24 + 8 * S(per * P * 1.2) + [0, 5, -3, 3][i] + 2 * w(6,
            i))
    }
    put('bank', 0, 0);
    put('pine', 0, 0);
    put('flag' + idx(24, 6), 291, 19)
    put('river', 0, 100)
    for (let j = 0; j < 2; j++)
        for (let i = 0; i < 4; i++) put('wave' + idx(11 + j * 3, 12, i * .26 + j * .53), 80 * i + 2 * w(3, i),
            102 + j * 36, .72 + .2 * gust)
    for (let i = 0; i < 3; i++) put('fog', wrap(q + i / 3) * 484 - 161, 89 + 2 * w(5, i), .76)
    put('pier', 196, 100)
    for (let [x, y] of [
            [240, 136],
            [268, 136],
            [297, 135],
            [230, 117],
            [36, 99],
            [192, 99]
        ]) put('gold' + idx(16, 12, x * .1), x - 13, y, x < 200 ? .32 : .84)
    for (let [x, y] of [
            [229, 76],
            [249, 80],
            [271, 84],
            [281, 84]
        ]) put('light', x - 15, y - 15, .75 + .16 * w(13, x) + .09 * w(33, y))
    for (let i = 0; i < 2; i++) put('fog', wrap(q * 2 + i * .5) * 486 - 162, 101 + 4 * w(3, i), .62)
    // 혼불이 뱃머리보다 먼저 나루터로 향한다.
    let a = ease((t - .15) / .85) * (1 - ease((t - 4.7) / 1.25)),
        lead = 14 + 207 * (1 - (1 - sat((t - .2) / 5)) ** 1.55)
    for (let j = 3; j >= 0; j--) put('fire' + idx(23, 6, .4 * j), lead - 8 - j * 5, 93 + 6 * S(t * 3 - j *
        .3) - j, a * (j === 0 ? 1 : .34 - j * .085))

    // 정박 직전에 속도를 줄이고 반동으로 네 칸 돌아온다.
    let progress = 1 - (1 - sat((t - .42) / 5)) ** 1.62
    let x = round(-59 + 227 * progress + 4 * ease((t - 4) / 1.1) - 4 * ease((t - 5.1) / .9)),
        y = round(126 + 1.1 * w(10) + .52 * w(17))
    put('shadow', x - 56, y + 9)
    let z = idx(16, 16, .05)
    if (t < 5.4) {
        put('ring' + z, x - 64 - z, y + 7, sat(5.4 - t))
        put('ring' + ((z + 8) % 16), x + 9, y + 6, sat(5.4 - t) * .72)
    }
    let pose = [0, 0, 0, 1, 1, 2, 3, 4, 4, 4, 5, 5, 5, 5, 6, 6, 6, 6, 7, 7][Math.floor(f * 8 / 20) % 20]
    put('pose' + pose, x - 16 + (t < 5 ? round(1.6 * w(16)) : 0), y - 39 + (t < 5 ? round(1 + w(16, 1.5)) :
        0))
    put('boat', x - 51, y - 7)
    put('gold' + idx(19), x + 19, y + 11, .74);
    put('light', x + 17, y - 19, .82 + .15 * w(19))
    let row = t < 4.94 ? z : 0
    put(t < 5 ? 'paddle' + row : 'rest' + Math.min(6, f - 100), x - 41, y - 23)
    if (t < 4.95 && z >= 2) put('ring' + (z - 2), x - 2 - z * 2.2, y + 7, sat((5.2 - t) * 2))
    if (t >= 4.95 && t < 5.75) put('ring' + (f - 99), x + 14, y + 5)
    for (let i = 0; i < 3; i++) put('fog', wrap(q + i / 3 + .15) * 481 - 160, 141 + i * 6 + 2 * w(3, i), .4)
    for (let j = 0; j < 11; j++) put('fire' + idx(20 + j, 6), [11, 45, 58, 102, 188, 206, 230, 277, 282, 155,
        243
    ][j] + 6 * w(2, j), [122, 142, 103, 138, 67, 99, 54, 137, 43, 73, 149][j] + 6 * w(4, j), (.5 +
        .5 * w(j % 4 + 2, 5 * j)) * (j === 4 ? .73 : .38))
    put('stones', 0, 150)
    for (let [u, v, p] of [
            [-18, 128, 0],
            [0, 143, 1],
            [275, 140, 2],
            [292, 127, 3]
        ]) put('reed' + round(4 + 2.5 * gust + 1.45 * w(7, p)), u, v)
    put('logo', 11, 57 + 6 * (1 - ease((t - 4.6) / 1.35)), ease((t - 4.6) / 1.35))
    if (t >= 5.4 && t < 6) put('star', 137, 56, S((t - 5.4) * Math.PI / .6))
    frames.push({
        values
    })
}
let data = {
    fps,
    loopStart,
    sprites: parts,
    frames
}
fs.writeFileSync(out + '/Harbor.json', JSON.stringify(data))
console.log(parts.length, ay + rh, Math.max(...frames.map(v => v.values.length / 4)))

fs.writeFileSync(path.join(out, "HarborTimeline.js"), 'window.harborTimeline=' + JSON.stringify(data) + ';\n')
