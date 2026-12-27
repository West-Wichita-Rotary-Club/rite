import { Route, Routes } from "react-router-dom";
import { Layout } from "./components/Layout.jsx";
import { Home } from "./pages/Home.jsx";
import { About } from "./pages/About.jsx";
import { Participate } from "./pages/Participate.jsx";
import { Community } from "./pages/Community.jsx";
import { History } from "./pages/History.jsx";
import { Stories } from "./pages/Stories.jsx";
import { Alumni } from "./pages/Alumni.jsx";
import { AlumniProfile } from "./pages/AlumniProfile.jsx";
import { Resources } from "./pages/Resources.jsx";
import { Faq } from "./pages/Faq.jsx";
import { Schools } from "./pages/Schools.jsx";
import { SchoolProfile } from "./pages/SchoolProfile.jsx";
import { Impact } from "./pages/Impact.jsx";
import { Register } from "./pages/Register.jsx";
import { Login } from "./pages/Login.jsx";
import { Account } from "./pages/Account.jsx";
import { Coordinator } from "./pages/Coordinator.jsx";
import { ContentEditor } from "./pages/ContentEditor.jsx";
import { Board } from "./pages/Board.jsx";
import { BoardTopic } from "./pages/BoardTopic.jsx";
import { Feedback } from "./pages/Feedback.jsx";
import { FeedbackInbox } from "./pages/FeedbackInbox.jsx";
import { Guide } from "./pages/Guide.jsx";
import { Training } from "./pages/Training.jsx";
import { NotFound } from "./pages/NotFound.jsx";

export function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Home />} />
        <Route path="about" element={<About />} />
        <Route path="participate" element={<Participate />} />
        <Route path="community" element={<Community />} />
        <Route path="history" element={<History />} />
        <Route path="stories" element={<Stories />} />
        <Route path="alumni" element={<Alumni />} />
        <Route path="alumni/:id" element={<AlumniProfile />} />
        <Route path="schools" element={<Schools />} />
        <Route path="schools/:slug" element={<SchoolProfile />} />
        <Route path="resources" element={<Resources />} />
        <Route path="faq" element={<Faq />} />
        <Route path="impact" element={<Impact />} />
        <Route path="register" element={<Register />} />
        <Route path="login" element={<Login />} />
        <Route path="account" element={<Account />} />
        <Route path="coordinator" element={<Coordinator />} />
        <Route path="edit" element={<ContentEditor />} />
        <Route path="board" element={<Board />} />
        <Route path="board/:id" element={<BoardTopic />} />
        <Route path="feedback" element={<Feedback />} />
        <Route path="feedback/inbox" element={<FeedbackInbox />} />
        <Route path="training" element={<Training />} />
        <Route path="guide" element={<Guide />} />
        <Route path="*" element={<NotFound />} />
      </Route>
    </Routes>
  );
}
