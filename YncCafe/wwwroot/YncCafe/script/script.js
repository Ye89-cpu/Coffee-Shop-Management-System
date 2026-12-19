/* Bean Boutique interactions — dependency-free vanilla JavaScript */
document.addEventListener('DOMContentLoaded', () => {
  // Responsive navigation
  const burger = document.getElementById('burgar-bar');
  const nav = document.querySelector('#header .nav-item');

  if (burger && nav) {
    burger.setAttribute('role', 'button');
    burger.setAttribute('tabindex', '0');
    burger.setAttribute('aria-label', 'Toggle navigation');
    burger.setAttribute('aria-expanded', 'false');

    const toggleNav = () => {
      const isOpen = nav.classList.toggle('show');
      burger.setAttribute('aria-expanded', String(isOpen));
    };

    burger.addEventListener('click', toggleNav);
    burger.addEventListener('keydown', (event) => {
      if (event.key === 'Enter' || event.key === ' ') {
        event.preventDefault();
        toggleNav();
      }
    });

    nav.querySelectorAll('a').forEach((link) => {
      link.addEventListener('click', () => {
        nav.classList.remove('show');
        burger.setAttribute('aria-expanded', 'false');
      });
    });
  }

  // Highlight the current page in the navigation
  const currentPage = window.location.pathname.split('/').pop() || 'index.html';
  document.querySelectorAll('#header .nav-item a').forEach((link) => {
    const targetPage = (link.getAttribute('href') || '').split('/').pop();
    if (targetPage === currentPage) {
      link.classList.add('active');
      link.setAttribute('aria-current', 'page');
    }
  });

  // Draggable 3D community gallery
  const slider = document.querySelector('.banner .slider');
  if (slider) {
    let rotation = 0;
    let startX = 0;
    let dragging = false;
    let lastMove = 0;

    slider.style.touchAction = 'pan-y';
    slider.addEventListener('pointerdown', (event) => {
      dragging = true;
      startX = event.clientX;
      lastMove = 0;
      slider.setPointerCapture(event.pointerId);
      slider.style.cursor = 'grabbing';
      slider.style.transition = 'none';
    });

    slider.addEventListener('pointermove', (event) => {
      if (!dragging) return;
      const delta = event.clientX - startX;
      startX = event.clientX;
      lastMove = delta;
      rotation += delta * 0.2;
      slider.style.transform = `perspective(1000px) rotateY(${rotation}deg)`;
    });

    const stopDragging = () => {
      if (!dragging) return;
      dragging = false;
      rotation += lastMove * 0.6;
      slider.style.cursor = 'grab';
      slider.style.transition = 'transform .45s ease-out';
      slider.style.transform = `perspective(1000px) rotateY(${rotation}deg)`;
      lastMove = 0;
    };

    slider.addEventListener('pointerup', stopDragging);
    slider.addEventListener('pointercancel', stopDragging);
    slider.addEventListener('lostpointercapture', stopDragging);

    window.setInterval(() => {
      if (!dragging && !document.hidden) {
        rotation -= 0.35;
        slider.style.transform = `perspective(1000px) rotateY(${rotation}deg)`;
      }
    }, 100);
  }

  // Welcome offer modal
  const welcomeModal = document.getElementById('welcomeModal');
  const closeButtons = document.querySelectorAll('.close-btn');
  const signupForm = document.getElementById('emailSignupForm');

  const closeModal = () => {
    if (welcomeModal) welcomeModal.style.display = 'none';
  };

  if (welcomeModal) {
    let hasVisited = false;
    try {
      hasVisited = sessionStorage.getItem('beanBoutiqueVisited') === 'true';
      if (!hasVisited) sessionStorage.setItem('beanBoutiqueVisited', 'true');
    } catch (error) {
      // If storage is unavailable, the modal still works for this page view.
    }
    if (!hasVisited) welcomeModal.style.display = 'block';

    welcomeModal.addEventListener('click', (event) => {
      if (event.target === welcomeModal) closeModal();
    });
  }

  closeButtons.forEach((button) => button.addEventListener('click', closeModal));
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') closeModal();
  });

  if (signupForm) {
    signupForm.addEventListener('submit', (event) => {
      event.preventDefault();
      closeModal();
      window.alert('Thank you for signing up! Your discount offer is ready.');
      signupForm.reset();
    });
  }
});
