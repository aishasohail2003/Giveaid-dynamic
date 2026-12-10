// Donation page helpers: quick-pick amount, card number input, card brand,
// live feedback while typing, and a check before the form is sent.
(function () {
    var rangeSelect = document.getElementById('AmountRangeId');
    var amountInput = document.getElementById('Amount');
    var cardInput = document.getElementById('CardNumber');
    var cvvInput = document.getElementById('Cvv');
    var brandLabel = document.getElementById('cardBrand');
    var cardHint = document.getElementById('cardHint');

    // Card numbers are not all the same length (for example Amex is 15 digits
    // and some Visa/Mastercard numbers are 19). Accept the usual range instead
    // of insisting on exactly 16 digits, which wrongly rejected valid cards.
    // The server checks the same range.
    var CARD_MIN_LENGTH = 13;
    var CARD_MAX_LENGTH = 19;

    // Picking an amount range fills the amount box with the range's lowest value
    if (rangeSelect && amountInput) {
        rangeSelect.addEventListener('change', function () {
            var option = rangeSelect.options[rangeSelect.selectedIndex];
            var min = option ? option.getAttribute('data-min') : null;
            if (min) {
                amountInput.value = min;
            }
        });
    }

    // Detects the card brand from the first digits
    function detectBrand(digits) {
        if (/^4/.test(digits)) return 'VISA';
        if (/^(5[1-5]|2(2[2-9]|[3-6]|7[01]|720))/.test(digits)) return 'MASTERCARD';
        if (/^3[47]/.test(digits)) return 'AMEX';
        if (/^(6011|65)/.test(digits)) return 'DISCOVER';
        return '';
    }

    function setHint(text, cssClass) {
        if (!cardHint) return;
        cardHint.textContent = text;
        cardHint.className = 'form-text ' + cssClass;
    }

    // Tells the person where they stand while they type
    function updateCardFeedback(digits) {
        cardInput.classList.remove('is-valid', 'is-invalid');

        if (digits.length === 0) {
            setHint('Enter the card number printed on your card.', 'text-muted');
        }
        else if (digits.length < CARD_MIN_LENGTH) {
            setHint(digits.length + ' of at least ' + CARD_MIN_LENGTH + ' digits entered.', 'text-muted');
        }
        else {
            cardInput.classList.add('is-valid');
            setHint('Card number looks good.', 'text-success');
        }

        if (brandLabel) {
            brandLabel.textContent = detectBrand(digits) || '\u00A0';
        }
    }

    if (cardInput) {
        cardInput.addEventListener('input', function () {
            var raw = cardInput.value;
            var caret = cardInput.selectionStart === null ? raw.length : cardInput.selectionStart;

            // Keep digits only, so spaces, dashes and letters (typed or pasted) are ignored
            var digits = raw.replace(/\D/g, '').slice(0, CARD_MAX_LENGTH);
            var digitsBeforeCaret = Math.min(
                raw.slice(0, caret).replace(/\D/g, '').length,
                digits.length
            );

            cardInput.value = digits;

            // Put the cursor back after the same digit, so editing in the middle works
            cardInput.setSelectionRange(digitsBeforeCaret, digitsBeforeCaret);

            updateCardFeedback(digits);
        });

        // The page may load with a number already filled in (after a server-side error)
        if (cardInput.value) {
            cardInput.dispatchEvent(new Event('input'));
        } else {
            updateCardFeedback('');
        }

        // Stop an incomplete or mistyped number before it is sent to the server.
        // Skip this when the form is using a saved card and the card fields are hidden.
        if (cardInput.form) {
            cardInput.form.addEventListener('submit', function (e) {
                if (cardInput.disabled || cardInput.offsetParent === null) return;

                var digits = cardInput.value.replace(/\D/g, '');
                var problem = null;

                if (digits.length < CARD_MIN_LENGTH || digits.length > CARD_MAX_LENGTH) {
                    problem = 'Card number must be between ' + CARD_MIN_LENGTH + ' and ' +
                        CARD_MAX_LENGTH + ' digits. You entered ' + digits.length + '.';
                }

                // Post digits only, even when the browser autofilled a formatted
                // number without firing an input event.
                cardInput.value = digits;

                if (problem) {
                    e.preventDefault();
                    cardInput.classList.remove('is-valid');
                    cardInput.classList.add('is-invalid');
                    setHint(problem, 'text-danger');
                    cardInput.focus();
                }
            });
        }
    }

    // CVV accepts digits only
    if (cvvInput) {
        cvvInput.addEventListener('input', function () {
            cvvInput.value = cvvInput.value.replace(/\D/g, '').substring(0, 4);
        });
    }
})();