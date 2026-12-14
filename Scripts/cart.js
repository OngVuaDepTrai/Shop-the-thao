// Scripts/cart.js - Giỏ hàng, mã giảm giá, yêu thích (fetch/AJAX)
// Cần: trang có @Html.AntiForgeryToken() (form Đăng xuất trong _Layout đã có sẵn khi đã đăng nhập)
// và (tùy chọn) phần tử #cart-count để cập nhật số lượng giỏ.

function getToken() {
  var el = document.querySelector('input[name="__RequestVerificationToken"]');
  return el ? el.value : '';
}

async function postJson(url, data) {
  var token = getToken();
  if (!token) { // chưa đăng nhập
    window.location.href = '/Account/Login?returnUrl=' + encodeURIComponent(location.pathname + location.search);
    return null;
  }
  var body = new URLSearchParams(Object.assign({}, data, { __RequestVerificationToken: token }));
  var res = await fetch(url, {
    method: 'POST',
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body: body
  });
  if (res.redirected) { window.location.href = res.url; return null; } // hết phiên -> trang Login
  return res.json();
}

function setCount(n) {
  var el = document.getElementById('cart-count');
  if (el) el.textContent = n;
}

// ---- Thêm vào giỏ: Tâm gọi addToCart(productVariantId, soLuong) ở trang chi tiết ----
async function addToCart(productVariantId, qty) {
  var r = await postJson('/Cart/Add', { productVariantId: productVariantId, quantity: qty || 1 });
  if (!r) return;
  if (r.success) { setCount(r.count); alert('Đã thêm vào giỏ hàng'); }
  else alert(r.message || 'Không thể thêm vào giỏ');
}

// ---- Trang giỏ hàng ----
async function updateQty(itemId, qty) {
  if (qty < 1) return removeItem(itemId);
  var r = await postJson('/Cart/Update', { itemId: itemId, quantity: qty });
  if (!r) return;
  if (r.message) alert(r.message);
  if (r.success) location.reload();
}

async function removeItem(itemId) {
  if (!confirm('Xóa sản phẩm này khỏi giỏ?')) return;
  var r = await postJson('/Cart/Remove', { itemId: itemId });
  if (r && r.success) location.reload();
}

async function applyCoupon() {
  var code = document.getElementById('coupon-code').value;
  var r = await postJson('/Cart/ApplyCoupon', { code: code });
  if (!r) return;
  if (r.success) location.reload();
  else {
    var msg = document.getElementById('coupon-msg');
    if (msg) msg.textContent = r.message;
  }
}

async function removeCoupon() {
  var r = await postJson('/Cart/RemoveCoupon', {});
  if (r && r.success) location.reload();
}

// ---- Yêu thích: toggleWishlist(productId, this) ----
async function toggleWishlist(productId, btn) {
  var r = await postJson('/Wishlist/Toggle', { productId: productId });
  if (!r) return;
  if (r.success && btn) {
    btn.classList.toggle('active', r.added);
    btn.innerHTML = r.added ? '<i class="bi bi-heart-fill"></i> Đã thích' : '<i class="bi bi-heart"></i> Yêu thích';
  }
}
