// SportHub - Scripts/site.js
// Client-side interactions & utilities for Nguyễn Minh Tâm's customer views

document.addEventListener('DOMContentLoaded', function () {
    // 1. Auto dismiss flash alerts after 5 seconds (static inline notices stay)
    const alerts = document.querySelectorAll('.alert-dismissible');
    alerts.forEach(function (alert) {
        setTimeout(function () {
            if (alert && alert.parentElement) {
                alert.style.transition = 'opacity 0.5s ease';
                alert.style.opacity = '0';
                setTimeout(() => alert.remove(), 500);
            }
        }, 5000);
    });

    // 2. Quantity counter (+ / -) in Product Details & Cart
    initQuantityControls();

    // 3. Product Gallery Image Switcher
    initGallerySwitcher();

    // 4. Variant selectors (Size & Color)
    initVariantSelectors();

    // 5. Connect Add to Cart & Buy Now buttons with CartController (AJAX)
    initProductCartActions();
});

// Quantity controls
function initQuantityControls() {
    document.querySelectorAll('.qty-control').forEach(function (control) {
        const input = control.querySelector('.qty-input');
        const btnMinus = control.querySelector('.qty-minus');
        const btnPlus = control.querySelector('.qty-plus');

        if (!input) return;

        if (btnMinus) {
            btnMinus.addEventListener('click', function (e) {
                e.preventDefault();
                let current = parseInt(input.value) || 1;
                const min = parseInt(input.getAttribute('min')) || 1;
                if (current > min) {
                    input.value = current - 1;
                    input.dispatchEvent(new Event('change'));
                }
            });
        }

        if (btnPlus) {
            btnPlus.addEventListener('click', function (e) {
                e.preventDefault();
                let current = parseInt(input.value) || 1;
                const max = parseInt(input.getAttribute('max')) || 999;
                if (current < max) {
                    input.value = current + 1;
                    input.dispatchEvent(new Event('change'));
                }
            });
        }
    });
}

// Product Details Gallery Switcher
function initGallerySwitcher() {
    const mainImg = document.getElementById('mainProductImage');
    const thumbs = document.querySelectorAll('.gallery-thumbs .thumb-item');

    if (!mainImg || thumbs.length === 0) return;

    thumbs.forEach(function (thumb) {
        thumb.addEventListener('click', function () {
            thumbs.forEach(t => t.classList.remove('active'));
            this.classList.add('active');

            const newSrc = this.getAttribute('data-img-src') || this.querySelector('img')?.src;
            if (newSrc && mainImg.src !== newSrc) {
                mainImg.style.opacity = '0.3';
                setTimeout(function () {
                    mainImg.src = newSrc;
                    mainImg.style.opacity = '1';
                }, 150);
            }
        });
    });
}

// Product Variant Selectors (Size & Color)
function initVariantSelectors() {
    // Size pills
    const sizePills = document.querySelectorAll('.size-picker .size-pill:not(.disabled)');
    const hiddenSizeInput = document.getElementById('selectedSize');

    sizePills.forEach(function (pill) {
        pill.addEventListener('click', function () {
            sizePills.forEach(p => p.classList.remove('active'));
            this.classList.add('active');
            const sizeVal = this.getAttribute('data-size') || this.innerText.trim();
            if (hiddenSizeInput) {
                hiddenSizeInput.value = sizeVal;
                hiddenSizeInput.dispatchEvent(new Event('change'));
            }
        });
    });

    // Color pills / chips
    const colorPills = document.querySelectorAll('.color-picker .color-pill:not(.disabled)');
    const hiddenColorInput = document.getElementById('selectedColor');

    colorPills.forEach(function (pill) {
        pill.addEventListener('click', function () {
            colorPills.forEach(p => p.classList.remove('active'));
            this.classList.add('active');
            const colorVal = this.getAttribute('data-color') || this.innerText.trim();
            if (hiddenColorInput) {
                hiddenColorInput.value = colorVal;
                hiddenColorInput.dispatchEvent(new Event('change'));
            }
        });
    });
}

// Resolve ProductVariantId from selected size & color and call CartController (AJAX)
function resolveSelectedVariantId() {
    var variants = window.productVariantsData || [];
    var sizeVal = (document.getElementById('selectedSize') || {}).value || '';
    var colorVal = (document.getElementById('selectedColor') || {}).value || '';

    var matched = variants.find(function (v) {
        return (!sizeVal || v.size === sizeVal) && (!colorVal || v.color === colorVal) && v.stock > 0;
    });
    if (!matched) {
        matched = variants.find(function (v) {
            return (!sizeVal || v.size === sizeVal) && v.stock > 0;
        }) || variants.find(function (v) { return v.stock > 0; }) || variants[0];
    }

    var hiddenVar = document.getElementById('selectedProductVariantId');
    var id = matched ? matched.id : (hiddenVar ? parseInt(hiddenVar.value, 10) : 0);
    if (hiddenVar && id) hiddenVar.value = id;
    return id;
}

function initProductCartActions() {
    var btnAdd = document.getElementById('btnAddCartAjax');
    var btnBuyNow = document.getElementById('btnBuyNowAjax');
    var qtyInput = document.querySelector('#addToCartForm .qty-input');

    if (btnAdd) {
        btnAdd.addEventListener('click', function () {
            var variantId = resolveSelectedVariantId();
            var qty = qtyInput ? (parseInt(qtyInput.value, 10) || 1) : 1;
            if (!variantId) {
                alert('Sản phẩm hiện chưa có phân loại còn hàng.');
                return;
            }
            if (typeof addToCart === 'function') {
                addToCart(variantId, qty);
            }
        });
    }

    if (btnBuyNow) {
        btnBuyNow.addEventListener('click', async function () {
            var variantId = resolveSelectedVariantId();
            var qty = qtyInput ? (parseInt(qtyInput.value, 10) || 1) : 1;
            var checkoutUrl = this.getAttribute('data-checkout-url') || '/Checkout';
            if (!variantId) {
                alert('Sản phẩm hiện chưa có phân loại còn hàng.');
                return;
            }
            if (typeof postJson === 'function') {
                var r = await postJson('/Cart/Add', { productVariantId: variantId, quantity: qty });
                if (!r) return;
                if (r.success) {
                    if (typeof setCount === 'function') setCount(r.count);
                    window.location.href = checkoutUrl;
                } else {
                    alert(r.message || 'Không thể thêm vào giỏ hàng.');
                }
            }
        });
    }
}

async function toggleWishlistIcon(productId, btn) {
    if (typeof postJson !== 'function') return;
    var r = await postJson('/Wishlist/Toggle', { productId: productId });
    if (r && r.success && btn) {
        btn.classList.toggle('active', r.added);
        btn.innerHTML = r.added ? '<i class="bi bi-heart-fill"></i>' : '<i class="bi bi-heart"></i>';
    }
}

