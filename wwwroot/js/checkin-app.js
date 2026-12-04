(function () {
    const h = React.createElement;
    const { useState, useEffect, useRef, useCallback } = React;

    const root = document.getElementById('root');
    const maSuKien = parseInt(root.dataset.maSuKien, 10);
    const tieuDe = root.dataset.tieuDe;
    const token = document.querySelector('input[name="__RequestVerificationToken"]').value;

    async function goiApi(url, options) {
        const res = await fetch(url, options);
        if (res.status === 401) throw new Error('Phiên đăng nhập đã hết hạn, hãy đăng nhập lại.');
        if (res.status === 403) throw new Error('Bạn không có quyền với sự kiện này.');
        if (!res.ok) throw new Error('Lỗi máy chủ (' + res.status + ').');
        return res.json();
    }

    function guiCheckIn(soVe, hinhThuc, lyDo) {
        return goiApi('/api/events/' + maSuKien + '/checkins', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify({ soVe: soVe, hinhThuc: hinhThuc, lyDo: lyDo || '' })
        });
    }

    function timNguoi(tuKhoa) {
        return goiApi('/api/events/' + maSuKien + '/checkins/search?tuKhoa=' + encodeURIComponent(tuKhoa));
    }

    function KetQua(props) {
        const kq = props.kq;
        if (!kq) return null;
        const chu = (kq.hoTen ? kq.hoTen + ' - ' : '') + kq.thongBao;
        return h('div', { className: (kq.thanhCong ? 'dg-notice' : 'ql-error') + ' mb-0' }, chu);
    }

    function Scanner(props) {
        const cb = useRef(props.onScan);
        cb.current = props.onScan;

        useEffect(function () {
            const scanner = new Html5Qrcode('reader');
            let daBat = false;
            let daHuy = false;

            scanner.start({ facingMode: 'environment' }, { fps: 10, qrbox: 250 },
                function (text) { cb.current(text); }, function () { })
                .then(function () {
                    if (daHuy) scanner.stop().catch(function () { });
                    else daBat = true;
                })
                .catch(function (err) { props.onLoi('Không mở được camera: ' + err); });

            return function () {
                daHuy = true;
                if (daBat) scanner.stop().catch(function () { });
            };
        }, []);

        return h('div', { id: 'reader', className: 'rounded-4 overflow-hidden border bg-dark', style: { width: '100%' } });
    }

    function ThuCong(props) {
        const [tuKhoa, setTuKhoa] = useState('');
        const [ds, setDs] = useState(null);
        const [loi, setLoi] = useState('');

        async function tim() {
            setLoi('');
            try { setDs(await timNguoi(tuKhoa)); }
            catch (e) { setLoi(e.message); }
        }

        async function checkIn(nguoi) {
            const lyDo = window.prompt('Nhập lý do check-in thủ công (ví dụ: khách quên điện thoại):');
            if (!lyDo || !lyDo.trim()) return;
            const kq = await props.onCheckIn(nguoi.soVe, 'ThuCong', lyDo.trim());
            if (kq && kq.thanhCong) {
                setDs(function (cu) {
                    return cu.map(function (x) {
                        return x.soVe === nguoi.soVe ? Object.assign({}, x, { trangThai: 'DaSuDung' }) : x;
                    });
                });
            }
        }

        return h('div', { className: 'eh-card h-100' },
            h('h2', { className: 'h5 fw-bold mb-1' }, 'Check-in thủ công'),
            h('p', { className: 'small text-muted mb-3' }, 'Dùng khi khách quên điện thoại hoặc mã QR không quét được.'),
            h('div', { className: 'input-group mb-3' },
                h('input', {
                    className: 'form-control', placeholder: 'Nhập tên hoặc email...', value: tuKhoa,
                    onChange: function (e) { setTuKhoa(e.target.value); },
                    onKeyDown: function (e) { if (e.key === 'Enter') tim(); }
                }),
                h('button', { className: 'dg-add rounded-start-0', type: 'button', onClick: tim }, 'Tìm kiếm')
            ),
            loi && h('div', { className: 'ql-error mb-2' }, loi),
            ds && ds.length === 0 && h('div', { className: 'text-muted small p-3 rounded-3 bg-light border text-center' }, 'Không tìm thấy người tham dự phù hợp.'),
            h('div', { className: 'd-grid gap-2' },
                ds && ds.map(function (nguoi) {
                    const daDung = nguoi.trangThai !== 'HopLe';
                    return h('div', {
                        key: nguoi.soVe,
                        className: 'd-flex justify-content-between align-items-center border rounded-3 p-3 bg-light'
                    },
                        h('div', null,
                            h('div', { className: 'fw-bold text-dark' }, nguoi.hoTen),
                            h('div', { className: 'small text-muted' }, nguoi.email)
                        ),
                        h('button', {
                            type: 'button',
                            className: nguoi.trangThai === 'DaSuDung' ? 'ql-btn is-go' : 'dg-add py-1 px-3',
                            disabled: daDung,
                            onClick: function () { checkIn(nguoi); }
                        }, nguoi.trangThai === 'DaSuDung' ? 'Đã check-in' : 'Check-in')
                    );
                })
            )
        );
    }

    function App() {
        const [kq, setKq] = useState(null);
        const [soThanhCong, setSoThanhCong] = useState(0);
        const [loiCamera, setLoiCamera] = useState('');
        const ban = useRef(false);

        const xuLy = useCallback(async function (soVe, hinhThuc, lyDo) {
            try {
                const r = await guiCheckIn(soVe, hinhThuc, lyDo);
                setKq(r);
                if (r.thanhCong) setSoThanhCong(function (n) { return n + 1; });
                return r;
            } catch (e) {
                const r = { thanhCong: false, thongBao: e.message };
                setKq(r);
                return r;
            }
        }, []);

        const khiQuet = useCallback(async function (text) {
            if (ban.current) return;
            ban.current = true;
            await xuLy(text, 'QR', '');
            setTimeout(function () { ban.current = false; }, 2500);
        }, [xuLy]);

        return h('div', null,
            h('header', { className: 'dg-head' },
                h('div', null,
                    h('span', { className: 'hm-eyebrow' }, 'Trạm check-in trực tiếp'),
                    h('h1', { className: 'ci-title' }, tieuDe)
                ),
                h('div', { className: 'eh-kpi-card py-2 px-3' },
                    h('div', { className: 'eh-kpi-val fs-4 text-success' }, soThanhCong),
                    h('div', { className: 'eh-kpi-lbl mt-0' }, 'Đã check-in phiên này')
                )
            ),
            h('div', { className: 'row g-4' },
                h('div', { className: 'col-lg-6' },
                    h('div', { className: 'eh-card h-100' },
                        h('h2', { className: 'h5 fw-bold mb-1' }, 'Quét mã QR bằng camera'),
                        h('p', { className: 'small text-muted mb-3' }, 'Đưa mã QR trên vé điện tử vào khung camera.'),
                        h(Scanner, { onScan: khiQuet, onLoi: setLoiCamera }),
                        loiCamera && h('div', { className: 'alert alert-warning rounded-3 mt-3 mb-0' }, loiCamera),
                        h('div', { className: 'mt-3' }, h(KetQua, { kq: kq }))
                    )
                ),
                h('div', { className: 'col-lg-6' }, h(ThuCong, { onCheckIn: xuLy }))
            )
        );
    }

    ReactDOM.createRoot(root).render(h(App));
})();
