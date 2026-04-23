# 🏥 Clinic Management System

[![Next.js](https://img.shields.io/badge/Frontend-Next.js-black?style=for-the-badge&logo=next.js)](https://nextjs.org/)
[![Supabase](https://img.shields.io/badge/Backend-Supabase-3ECF8E?style=for-the-badge&logo=supabase)](https://supabase.com/)
[![Tailwind CSS](https://img.shields.io/badge/Design-Tailwind_CSS-38B2AC?style=for-the-badge&logo=tailwind-css)](https://tailwindcss.com/)
[![Cybersecurity](https://img.shields.io/badge/Security-Hardened-red?style=for-the-badge&logo=dependabot)](https://github.com/features/security)

A high-performance, web-based platform designed to streamline clinical workflows. This system empowers doctors and administrative staff with real-time data synchronization, secure health records, and an intuitive interface to manage the modern healthcare environment efficiently.

---

## 🚀 Core Features

-   **🔄 Real-time Synchronization**: Powered by **Supabase**, ensuring patient data and appointment updates are reflected across all workstations instantly.
-   **📁 Secure Patient Records**: Comprehensive Digital Health Records (EHR) including medical history, prescriptions, and diagnostic reports.
-   **📅 Smart Booking System**: An interactive scheduling dashboard that prevents overlaps and optimizes doctor availability.
-   **📊 Clinical Analytics**: Visualized data insights for daily patient visits and clinic performance metrics.
-   **🔐 Role-Based Access**: Distinct permissions for Doctors, Nurses, and Admin staff to ensure data integrity.

---

## 🛠️ Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Frontend** | [Next.js](https://nextjs.org/) (React Framework) |
| **Styling** | [Tailwind CSS](https://tailwindcss.com/) |
| **Backend/Database** | [Supabase](https://supabase.com/) (PostgreSQL) |
| **Authentication** | Supabase Auth (JWT) |
| **State Management** | React Context API / TanStack Query |

---

## 🔒 Cybersecurity & Data Protection

As a **Cybersecurity Specialist**, security is the foundation of this project. The following measures have been implemented to protect sensitive patient data:

-   **🛡️ Row-Level Security (RLS)**: Fine-grained access control at the database level. Users can only access data records they are explicitly authorized to view or modify.
-   **📡 Encrypted Transmission**: All data in transit is protected using industry-standard **SSL/TLS encryption**, preventing man-in-the-middle attacks.
-   **🔑 Environment Protection**: Sensitive credentials (API Keys, Database URLs) are managed strictly via `.env` files and are never exposed in the source code.
-   **🛡️ JWT-Based Auth**: Secure session management using JSON Web Tokens to prevent unauthorized access and session hijacking.

---

## ⚙️ Installation & Setup

Follow these steps to get the project running locally:

1.  **Clone the Repository**
    ```bash
    git clone https://github.com/taherwael/clinic-management-system.git
    cd clinic-management-system
    ```

2.  **Install Dependencies**
    ```bash
    npm install
    ```

3.  **Configure Environment Variables**
    Create a `.env.local` file in the root directory and add your Supabase credentials:
    ```env
    NEXT_PUBLIC_SUPABASE_URL=your_supabase_url
    NEXT_PUBLIC_SUPABASE_ANON_KEY=your_supabase_anon_key
    ```

4.  **Run the Development Server**
    ```bash
    npm run dev
    ```
    Open [http://localhost:3000](http://localhost:3000) to view the application.

---

## 👤 Author

**Taher Wael**
*Cybersecurity Specialist & Full-Stack Developer*

-   **LinkedIn**: [Taher Wael](https://www.linkedin.com/in/taherwael/)
-   **GitHub**: [@taherwael](https://github.com/taherwael)

---

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
